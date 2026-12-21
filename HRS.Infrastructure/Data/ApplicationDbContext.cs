using HRS.Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HRS.Infrastructure.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<DailyReport> DailyReports { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<GeneralConfiguration> GeneralConfigurations { get; set; }
        public DbSet<GroupPageRule> GroupPageRules { get; set; }
        public DbSet<GroupRule> GroupRules { get; set; }
        public DbSet<OfficialVacation> OfficialVacations { get; set; }
        public DbSet<Page> Pages { get; set; }
        public DbSet<Salary> Salaries { get; set; }
        public DbSet<WeeklyVacation> WeeklyVacations { get; set; }
        public DbSet<WorkInfo> WorkInfos { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Employee>(employee =>
            {
                employee.Property(e => e.EmployeeNameKey)
                    .HasMaxLength(Employee.EmployeeNameKeyMaxLength);

                
                employee.HasIndex(e => e.EmployeeNameKey)
                    .HasDatabaseName(Employee.EmployeeNameKeyIndexName)
                    .IsUnique()
                    .HasFilter("[Discriminator] = N'Employee' AND [EmployeeNameKey] IS NOT NULL");
            });
        }
    }
}
