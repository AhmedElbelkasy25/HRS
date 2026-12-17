using HRS.Application.IServices;
using Microsoft.Extensions.Logging;

namespace HRS.Application.Services
{
    // In process counters for the two bans. The state lives in this process only, so an
    // application restart clears every counter and every ban; that is deliberate, the app
    // has no shared store for it and a restart is not something a visitor can trigger.
    public sealed class RateLimitService(ILogger<RateLimitService> logger) : IRateLimitService
    {
        // Ten failed sign ins inside ten minutes for the same address and user name stop
        // that pair for one minute. A second trip inside the hour stops it for five.
        private static readonly TimeSpan SignInWindow = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan SignInBan = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan RepeatBan = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan RepeatWindow = TimeSpan.FromHours(1);
        private const int SignInFailureLimit = 10;

        // More than a hundred and twenty requests inside ten seconds stop the address for
        // five minutes.
        private static readonly TimeSpan RequestWindow = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan RequestBan = TimeSpan.FromMinutes(5);
        private const int RequestLimit = 120;

        // Nothing prunes the counters on a timer, so a flood of made up user names is
        // trimmed once the table grows past this many entries.
        private const int EntryLimit = 20000;

        private readonly Lock gate = new();
        private readonly Dictionary<string, SignInAttempts> signIns = [];
        private readonly Dictionary<string, RequestTraffic> traffic = [];

        public TimeSpan? SignInBanRemaining(string address, string userName)
        {
            var key = Key(address, userName);
            var now = DateTimeOffset.UtcNow;

            lock (gate)
            {
                if (!signIns.TryGetValue(key, out var attempts))
                {
                    return null;
                }

                return Remaining(attempts, now);
            }
        }

        public TimeSpan? RegisterFailedSignIn(string address, string userName)
        {
            var key = Key(address, userName);
            var now = DateTimeOffset.UtcNow;

            lock (gate)
            {
                Prune(now);

                if (!signIns.TryGetValue(key, out var attempts))
                {
                    attempts = new SignInAttempts();
                    signIns[key] = attempts;
                }

                if (Remaining(attempts, now) is { } stillBanned)
                {
                    return stillBanned;
                }

                while (attempts.Failures.Count > 0 && now - attempts.Failures.Peek() > SignInWindow)
                {
                    attempts.Failures.Dequeue();
                }

                attempts.Failures.Enqueue(now);

                if (attempts.Failures.Count < SignInFailureLimit)
                {
                    return null;
                }

                var repeat = attempts.LastBanAt is { } lastBan && now - lastBan <= RepeatWindow;
                var duration = repeat ? RepeatBan : SignInBan;

                attempts.BannedUntil = now + duration;
                attempts.LastBanAt = now;
                attempts.Failures.Clear();

                logger.LogWarning(
                    "Sign in stopped for {Address} and {UserName} for {Minutes} minutes",
                    address, userName, duration.TotalMinutes);

                return duration;
            }
        }

        public void RegisterSuccessfulSignIn(string address, string userName)
        {
            var key = Key(address, userName);

            lock (gate)
            {
                signIns.Remove(key);
            }
        }

        public TimeSpan? RequestBanRemaining(string address)
        {
            var now = DateTimeOffset.UtcNow;

            lock (gate)
            {
                if (!traffic.TryGetValue(address, out var entry) || entry.BannedUntil is not { } until)
                {
                    return null;
                }

                if (until > now)
                {
                    return until - now;
                }

                entry.BannedUntil = null;
                entry.Requests.Clear();

                return null;
            }
        }

        public TimeSpan? RegisterRequest(string address)
        {
            var now = DateTimeOffset.UtcNow;

            lock (gate)
            {
                Prune(now);

                if (!traffic.TryGetValue(address, out var entry))
                {
                    entry = new RequestTraffic();
                    traffic[address] = entry;
                }

                if (entry.BannedUntil is { } until)
                {
                    if (until > now)
                    {
                        return until - now;
                    }

                    entry.BannedUntil = null;
                    entry.Requests.Clear();
                }

                entry.Requests.Enqueue(now);

                while (entry.Requests.Count > 0 && now - entry.Requests.Peek() > RequestWindow)
                {
                    entry.Requests.Dequeue();
                }

                if (entry.Requests.Count <= RequestLimit)
                {
                    return null;
                }

                entry.BannedUntil = now + RequestBan;
                entry.Requests.Clear();

                logger.LogWarning(
                    "Requests stopped for {Address} for {Minutes} minutes",
                    address, RequestBan.TotalMinutes);

                return RequestBan;
            }
        }

        private static TimeSpan? Remaining(SignInAttempts attempts, DateTimeOffset now)
        {
            if (attempts.BannedUntil is not { } until)
            {
                return null;
            }

            if (until > now)
            {
                return until - now;
            }

            // The ban has been served, so the pair starts again with an empty count.
            attempts.BannedUntil = null;
            attempts.Failures.Clear();

            return null;
        }

        private static string Key(string address, string userName)
        {
            return string.Concat(address, "|", userName.Trim().ToLowerInvariant());
        }

        private void Prune(DateTimeOffset now)
        {
            if (signIns.Count >= EntryLimit)
            {
                var idle = signIns
                    .Where(pair => pair.Value.IsIdle(now, SignInWindow, RepeatWindow))
                    .Select(pair => pair.Key)
                    .ToList();

                foreach (var key in idle)
                {
                    signIns.Remove(key);
                }
            }

            if (traffic.Count >= EntryLimit)
            {
                var idle = traffic
                    .Where(pair => pair.Value.IsIdle(now, RequestWindow))
                    .Select(pair => pair.Key)
                    .ToList();

                foreach (var key in idle)
                {
                    traffic.Remove(key);
                }
            }
        }

        private sealed class SignInAttempts
        {
            public Queue<DateTimeOffset> Failures { get; } = new();
            public DateTimeOffset? BannedUntil { get; set; }
            public DateTimeOffset? LastBanAt { get; set; }

            public bool IsIdle(DateTimeOffset now, TimeSpan window, TimeSpan repeatWindow)
            {
                if (BannedUntil is { } until && until > now)
                {
                    return false;
                }

                if (LastBanAt is { } lastBan && now - lastBan <= repeatWindow)
                {
                    return false;
                }

                return Failures.Count == 0 || now - Failures.Max() > window;
            }
        }

        private sealed class RequestTraffic
        {
            public Queue<DateTimeOffset> Requests { get; } = new();
            public DateTimeOffset? BannedUntil { get; set; }

            public bool IsIdle(DateTimeOffset now, TimeSpan window)
            {
                if (BannedUntil is { } until && until > now)
                {
                    return false;
                }

                return Requests.Count == 0 || now - Requests.Max() > window;
            }
        }
    }
}
