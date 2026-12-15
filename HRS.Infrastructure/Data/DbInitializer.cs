using HRS.Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace HRS.Infrastructure.Data
{
    public static class DbInitializer
    {
        public const string HrRole = "Hr";
        public const string UserRole = "User";

        public static async Task InitializeAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            await context.Database.MigrateAsync();

            string[] roles = [HrRole, UserRole];
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            const string hrEmail = "hr123@Pioneers-Sulotions.com";
            const string hrPassword = "@Aa123456";

            var admin = await userManager.FindByEmailAsync(hrEmail);
            if (admin is null)
            {
                admin = new ApplicationUser
                {
                    UserName = "hr123",
                    Email = hrEmail,
                    FullName = "Admin",
                    EmailConfirmed = true,
                    PhoneNumberConfirmed = true
                };

                var result = await userManager.CreateAsync(admin, hrPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, HrRole);
                }
                else
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new Exception($"Failed to create admin user: {errors}");
                }
            }
            else
            {
                if (!await userManager.IsInRoleAsync(admin, HrRole))
                {
                    await userManager.AddToRoleAsync(admin, HrRole);
                }
            }
        }
    }
}
