using FluentValidation;
using HRS.Application.Adjustments;
using HRS.Application.IRepositories;
using HRS.Application.IServices;
using HRS.Application.Services;
using HRS.Application.Validators;
using HRS.Domain.Models;
using HRS.Infrastructure.Data;
using HRS.Infrastructure.Repositories;
using HRS.Middleware;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HRS
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllersWithViews();

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
                {
                    options.SignIn.RequireConfirmedAccount = false;
                    options.Password.RequiredLength = 6;
                })
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();


            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";
            });

            // inject services
            
            
            builder.Services.AddSingleton<IRateLimitService, RateLimitService>();

            builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();


            builder.Services.AddScoped<IAccountService, AccountService>();
            builder.Services.AddScoped<IGroupService, GroupService>();
            builder.Services.AddScoped<IEmployeeService, EmployeeService>();
            builder.Services.AddScoped<IDepartmentService, DepartmentService>();
            builder.Services.AddScoped<ISettingsService, SettingsService>();
            builder.Services.AddScoped<IOfficialVacationService, OfficialVacationService>();
            builder.Services.AddScoped<IAttendanceService, AttendanceService>();
            builder.Services.AddScoped<ISalaryService, SalaryService>();
            builder.Services.AddScoped<IPermissionService, PermissionService>();
            builder.Services.AddSingleton<IBusinessClock>(_ =>
                new BusinessClock(builder.Configuration["BusinessTimeZone"]));



            // inject validators

            builder.Services.AddValidatorsFromAssemblyContaining<EmployeeFormValidator>(ServiceLifetime.Scoped);
            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                try
                {
                    var context = services.GetRequiredService<ApplicationDbContext>();
                    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
                    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
                    var logger = services.GetRequiredService<ILogger<Program>>();

                    var adminSection = builder.Configuration.GetSection("BootstrapAdmin");
                    var adminUserName = adminSection["UserName"];
                    var adminEmail = adminSection["Email"];
                    var adminPassword = adminSection["Password"];

                    BootstrapAdmin? bootstrapAdmin = null;

                    if (!string.IsNullOrWhiteSpace(adminUserName) &&
                        !string.IsNullOrWhiteSpace(adminEmail) &&
                        !string.IsNullOrWhiteSpace(adminPassword))
                    {
                        bootstrapAdmin = new BootstrapAdmin(
                            adminUserName,
                            adminEmail,
                            adminSection["FullName"] ?? "Administrator",
                            adminPassword);
                    }
                    else
                    {
                        logger.LogWarning(
                            "No BootstrapAdmin is configured, so no HR account was created. Set BootstrapAdmin:UserName, BootstrapAdmin:Email and BootstrapAdmin:Password with user secrets or environment variables.");
                    }

                    await DbInitializer.InitializeAsync(context, userManager, roleManager, bootstrapAdmin);
                }
                catch (Exception ex)
                {
                    var logger = services.GetRequiredService<ILogger<Program>>();
                    logger.LogError(ex, "An error occurred while seeding the database.");
                }
            }

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            app.UseMiddleware<RequestBurstMiddleware>();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseStaticFiles();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
