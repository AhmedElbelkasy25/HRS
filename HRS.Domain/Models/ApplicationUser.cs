using Microsoft.AspNetCore.Identity;

namespace HRS.Domain.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string? FullName { get; set; }
        public string UserType { get; set; } = string.Empty;
        public string? Address { get; set; } = string.Empty;

        public int? GroupRuleId { get; set; }
        public GroupRule? GroupRule { get; set; }
    }
}
