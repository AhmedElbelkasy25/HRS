namespace HRS.Application.IServices
{
    public interface IRateLimitService
    {
        TimeSpan? SignInBanRemaining(string address, string userName);
        TimeSpan? RegisterFailedSignIn(string address, string userName);
        void RegisterSuccessfulSignIn(string address, string userName);
        TimeSpan? RequestBanRemaining(string address);
        TimeSpan? RegisterRequest(string address);
    }
}
