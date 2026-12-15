using HRS.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace HRS.Domain.Models
{

    public class Employee : ApplicationUser
    {
        public EmployeeGender Gender { get; set; } 
        public string Nationality { get; set; } = string.Empty;
        public string NationId { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;
        public WorkInfo WorkInfo { get; set; } = null!;
        public ICollection<Salary> Salaries { get; set; } = [];
        public ICollection<DailyReport> DailyReports { get; set; } = [];
    }
}
