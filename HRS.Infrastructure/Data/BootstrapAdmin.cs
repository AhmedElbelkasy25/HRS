namespace HRS.Infrastructure.Data
{
    // The first HR account is only created when these values are supplied from local
    // configuration (user secrets or environment variables). Nothing is hard coded.
    public sealed record BootstrapAdmin(string UserName, string Email, string FullName, string Password);
}
