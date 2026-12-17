using HRS.Application.IServices;

namespace HRS.Middleware
{
    // Counts every request per address and sends a banned address to the too many requests
    // page. Static files are not counted, because a single page view asks for several of
    // them and they are not what a flood looks like.
    public sealed class RequestBurstMiddleware(RequestDelegate next)
    {
        public const string TooManyRequestsPath = "/Home/TooManyRequests";

        private static readonly string[] StaticPrefixes =
        [
            "/css", "/js", "/lib", "/images", "/favicon"
        ];

        private static readonly string[] StaticExtensions =
        [
            ".css", ".js", ".map", ".png", ".jpg", ".jpeg", ".gif", ".svg", ".ico",
            ".webp", ".woff", ".woff2", ".ttf", ".eot"
        ];

        public async Task InvokeAsync(HttpContext context, IRateLimitService rateLimitService)
        {
            if (!IsStaticFile(context.Request.Path))
            {
                var address = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                if (rateLimitService.RegisterRequest(address) is not null)
                {
                    context.Request.Path = TooManyRequestsPath;
                    context.Request.QueryString = QueryString.Empty;
                }
            }

            await next(context);
        }

        private static bool IsStaticFile(PathString path)
        {
            var value = path.Value ?? string.Empty;

            if (StaticPrefixes.Any(prefix => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            var extension = Path.GetExtension(value);

            return extension.Length > 0 &&
                   StaticExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
        }
    }
}
