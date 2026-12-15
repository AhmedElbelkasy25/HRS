using HRS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.Text;

namespace HRS.Application.IRepositories
{
    public interface IUnitOfWork
    {
        public IRepository<ApplicationUser> ApplicationUsers { get; }


        public IRepository<DailyReport> DailyReports { get; }

        public IRepository<Department> Departments { get; }


        public IRepository<Employee> Employees { get; }


        public IRepository<GeneralConfiguration> GeneralConfigurations { get; }


        public IRepository<GroupPageRule> GroupPageRules { get; }


        public IRepository<GroupRule> GroupRules { get; }


        public IRepository<OfficialVacation> OfficialVacations { get; }


        public IRepository<Page> Pages { get; }


        public IRepository<Salary> Salaries { get; }


        public IRepository<WeeklyVacation> WeeklyVacations { get; }


        public IRepository<WorkInfo> WorkInfos { get; }

        Task CommitAsync();

        Task<IDbContextTransaction> BeginTransactionAsync();

        void Dispose();
    }
}
