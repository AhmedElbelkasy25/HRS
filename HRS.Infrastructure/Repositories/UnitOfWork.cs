using HRS.Application.IRepositories;
using HRS.Domain.Models;
using HRS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.Text;

namespace HRS.Infrastructure.Repositories
{
    public class UnitOfWork(ApplicationDbContext context) : IUnitOfWork
    {
        private readonly ApplicationDbContext _context = context;

        private IRepository<ApplicationUser>? _applicationUsers;
        public IRepository<ApplicationUser> ApplicationUsers => _applicationUsers ??= new Repository<ApplicationUser>(_context);

        private IRepository<DailyReport>? _dailyReports;
        public IRepository<DailyReport> DailyReports => _dailyReports ??= new Repository<DailyReport>(_context);

        private IRepository<Department>? _departments;
        public IRepository<Department> Departments => _departments ??= new Repository<Department>(_context);

        private IRepository<Employee>? _employees;
        public IRepository<Employee> Employees => _employees ??= new Repository<Employee>(_context);

        private IRepository<GeneralConfiguration>? _generalConfigurations;
        public IRepository<GeneralConfiguration> GeneralConfigurations => _generalConfigurations ??= new Repository<GeneralConfiguration>(_context);

        private IRepository<GroupPageRule>? _groupPageRules;
        public IRepository<GroupPageRule> GroupPageRules => _groupPageRules ??= new Repository<GroupPageRule>(_context);

        private IRepository<GroupRule>? _groupRules;
        public IRepository<GroupRule> GroupRules => _groupRules ??= new Repository<GroupRule>(_context);

        private IRepository<OfficialVacation>? _officialVacations;
        public IRepository<OfficialVacation> OfficialVacations => _officialVacations ??= new Repository<OfficialVacation>(_context);

        private IRepository<Page>? _pages;
        public IRepository<Page> Pages => _pages ??= new Repository<Page>(_context);

        private IRepository<Salary>? _salaries;
        public IRepository<Salary> Salaries => _salaries ??= new Repository<Salary>(_context);

        private IRepository<WeeklyVacation>? _weeklyVacations;
        public IRepository<WeeklyVacation> WeeklyVacations => _weeklyVacations ??= new Repository<WeeklyVacation>(_context);

        private IRepository<WorkInfo>? _workInfos;
        public IRepository<WorkInfo> WorkInfos => _workInfos ??= new Repository<WorkInfo>(_context);

        public async Task CommitAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task<IDbContextTransaction> BeginTransactionAsync()
        {
            return await _context.Database.BeginTransactionAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
