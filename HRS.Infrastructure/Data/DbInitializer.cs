using HRS.Domain.Constants;
using HRS.Domain.Enums;
using HRS.Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HRS.Infrastructure.Data
{
    public static class DbInitializer
    {
        public const string HrRole = Roles.Hr;
        public const string UserRole = Roles.User;

        public static async Task InitializeAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            BootstrapAdmin? bootstrapAdmin)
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

            if (bootstrapAdmin is not null)
            {
                var admin = await userManager.FindByEmailAsync(bootstrapAdmin.Email);

                if (admin is null)
                {
                    admin = new ApplicationUser
                    {
                        UserName = bootstrapAdmin.UserName,
                        Email = bootstrapAdmin.Email,
                        FullName = bootstrapAdmin.FullName,
                        EmailConfirmed = true,
                        PhoneNumberConfirmed = true
                    };

                    var result = await userManager.CreateAsync(admin, bootstrapAdmin.Password);

                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(admin, HrRole);
                    }
                    else
                    {
                        var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                        throw new Exception($"Failed to create the bootstrap HR user: {errors}");
                    }
                }
                else if (!await userManager.IsInRoleAsync(admin, HrRole))
                {
                    await userManager.AddToRoleAsync(admin, HrRole);
                }
            }

            await SeedPagesAsync(context);
            await SeedDepartmentsAsync(context);
            await SeedConfigurationAsync(context);
        }

        private static async Task SeedPagesAsync(ApplicationDbContext context)
        {
            var existing = await context.Pages.Select(p => p.Name).ToListAsync();

            foreach (var page in Pages.All)
            {
                if (!existing.Contains(page))
                {
                    context.Pages.Add(new Page { Name = page });
                }
            }

            await context.SaveChangesAsync();
        }

        private static async Task SeedDepartmentsAsync(ApplicationDbContext context)
        {
            string[] departments = ["تطوير البرمجيات", "المبيعات", "الحسابات", "الموارد البشرية"];
            var existing = await context.Departments.Select(d => d.Name).ToListAsync();

            foreach (var department in departments)
            {
                if (!existing.Contains(department))
                {
                    context.Departments.Add(new Department { Name = department });
                }
            }

            await context.SaveChangesAsync();
        }

        private static async Task SeedConfigurationAsync(ApplicationDbContext context)
        {
            if (!await context.GeneralConfigurations.AnyAsync())
            {
                context.GeneralConfigurations.Add(new GeneralConfiguration
                {
                    Name = "General",
                    ExtraHourMultiplier = 2,
                    DeductionHourMultiplier = 2
                });
            }

            if (!await context.WeeklyVacations.AnyAsync())
            {
                context.WeeklyVacations.AddRange(
                    new WeeklyVacation { Day = WeekDays.Friday },
                    new WeeklyVacation { Day = WeekDays.Saturday });
            }

            await context.SaveChangesAsync();
        }
    }
}
