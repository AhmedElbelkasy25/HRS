using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;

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
