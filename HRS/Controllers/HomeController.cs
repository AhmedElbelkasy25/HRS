using HRS.Application.IServices;
using HRS.Application.ViewModels;
using HRS.Domain.Constants;
using HRS.Domain.Enums;
using HRS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace HRS.Controllers
{
    [Authorize]
    public class HomeController(
        IEmployeeService employeeService,
        IDepartmentService departmentService,
        IAttendanceService attendanceService,
        ISalaryService salaryService,
        IPermissionService permissionService) : Controller
    {
        public async Task<IActionResult> Index()
        {
            var userName = User.Identity?.Name;
            var today = DateTime.Today;
            var cards = new List<DashboardCardVm>();

            if (await permissionService.CanAsync(userName, Pages.Employees, PageAction.View))
            {
                var employees = await employeeService.GetEmployeesAsync(null, 1, 1);

                cards.Add(new DashboardCardVm
                {
                    Label = "الموظفون",
                    Icon = "ti-users",
                    Value = employees.Employees.TotalCount.ToString(),
                    Hint = "إجمالي الموظفين المسجلين",
                    Controller = "Employees"
                });
            }

            if (await permissionService.CanAsync(userName, Pages.Departments, PageAction.View))
            {
                var departments = await departmentService.GetDepartmentsPageAsync(1, 1);

                cards.Add(new DashboardCardVm
                {
                    Label = "الأقسام",
                    Icon = "ti-building",
                    Value = departments.Departments.TotalCount.ToString(),
                    Hint = "أقسام العمل المسجلة",
                    Controller = "Departments"
                });
            }

            if (await permissionService.CanAsync(userName, Pages.Attendance, PageAction.View))
            {
                var attendance = await attendanceService.SearchAsync(
                    new AttendanceSearchVm { From = today, To = today }, 1, 1);

                cards.Add(new DashboardCardVm
                {
                    Label = "حضور اليوم",
                    Icon = "ti-clock",
                    Value = attendance.Result.TotalCount.ToString(),
                    Hint = "سجلات الحضور والانصراف اليوم",
                    Controller = "Attendance"
                });
            }

            if (await permissionService.CanAsync(userName, Pages.Salaries, PageAction.View))
            {
                var report = await salaryService.GetReportAsync(null, today.Month, today.Year, 1, 1);

                cards.Add(new DashboardCardVm
                {
                    Label = $"رواتب {DisplayNames.Month(today.Month)} {today.Year}",
                    Icon = "ti-wallet",
                    Value = $"{DisplayNames.Money(report.Model.TotalNetSalary)} ج.م",
                    Hint = "صافي رواتب الشهر الحالي",
                    Controller = "Salaries"
                });
            }

            return View(new DashboardVm { Cards = cards });
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [AllowAnonymous]
        public IActionResult TooManyRequests()
        {
            Response.StatusCode = StatusCodes.Status429TooManyRequests;

            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [AllowAnonymous]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
