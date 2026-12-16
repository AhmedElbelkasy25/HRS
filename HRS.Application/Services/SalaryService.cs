using HRS.Application.IRepositories;
using HRS.Application.Paging;
using HRS.Application.IServices;
using HRS.Application.ViewModels;
using HRS.Domain.Enums;
using HRS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HRS.Application.Services
{
    public class SalaryService(
        IUnitOfWork unitOfWork,
        ILogger<SalaryService> logger) : ISalaryService
    {
        public async Task<(bool Success, string Message, SalaryReportVm Model)> GetReportAsync(string? employeeId, int? month, int? year, int page, int pageSize)
        {
            var model = new SalaryReportVm
            {
                EmployeeId = employeeId,
                Month = month ?? DateTime.Today.Month,
                Year = year ?? DateTime.Today.Year
            };

            try
            {
                model.Employees = await GetEmployeeOptionsAsync();

                var query = unitOfWork.Salaries
                    .GetQueryable(tracked: false)
                    .Where(s => s.Month == model.Month && s.Year == model.Year);

                if (!string.IsNullOrEmpty(employeeId))
                {
                    query = query.Where(s => s.EmployeeId == employeeId);
                }

                if (await query.AnyAsync())
                {
                    var rows = await query
                        .OrderBy(s => s.Employee.FullName)
                        .ThenBy(s => s.Id)
                        .Select(s => new SalaryRowVm
                        {
                            Id = s.Id,
                            EmployeeId = s.EmployeeId,
                            EmployeeName = s.Employee.FullName ?? string.Empty,
                            Department = s.Employee.Department != null ? s.Employee.Department.Name : string.Empty,
                            BasicSalary = s.Employee.WorkInfo != null ? s.Employee.WorkInfo.Salary : 0,
                            AttendanceDays = s.AttendanceDays,
                            AbsenceDays = s.AbsenceDays,
                            ExtraHours = s.ExtraHours,
                            DeductedHours = s.DeductedHours,
                            BonusMoney = s.BonusMoney,
                            DeductedMoney = s.DeductedMoney,
                            NetSalary = s.NetSalary
                        })
                        .ToPagedResultAsync(page, pageSize);

                    model.Rows = rows.Items;
                    model.TotalCount = rows.TotalCount;
                    model.TotalNetSalary = await query.SumAsync(s => s.NetSalary);

                    return (true, string.Empty, model);
                }

                // No saved rows for the month yet, so the screen shows the preview that the
                // calculation would write. Those rows are built per employee in C# from the
                // month's attendance, which is why this branch pages in memory: the formula
                // has to run before the rows exist. Generated salaries page in the database.
                var calculated = await CalculateAsync(model.Month, model.Year, employeeId);
                var paged = PagedResultVm<SalaryRowVm>.FromAll(calculated, page, pageSize);

                model.Rows = paged.Items;
                model.TotalCount = paged.TotalCount;
                model.TotalNetSalary = calculated.Sum(row => row.NetSalary);

                return (true, string.Empty, model);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Loading the salary report failed");
                return (false, "حدث خطأ أثناء تحميل تقرير الرواتب", model);
            }
        }

        public async Task<(bool Success, string Message, int Count)> GenerateAsync(int month, int year)
        {
            try
            {
                if (month < 1 || month > 12)
                {
                    return (false, "من فضلك اختر شهر صحيح", 0);
                }

                if (year < 2008 || year > DateTime.Today.Year)
                {
                    return (false, "من فضلك اختر سنة صحيحه", 0);
                }

                var rows = await CalculateAsync(month, year, null);

                if (rows.Count == 0)
                {
                    return (false, "لا يوجد موظفون لحساب رواتبهم", 0);
                }

                var existing = (await unitOfWork.Salaries.GetAsync(expression: s => s.Month == month && s.Year == year)).ToList();

                foreach (var row in rows)
                {
                    var salary = existing.FirstOrDefault(s => s.EmployeeId == row.EmployeeId);

                    if (salary is null)
                    {
                        salary = new Salary { EmployeeId = row.EmployeeId, Month = month, Year = year };
                        Fill(salary, row);
                        await unitOfWork.Salaries.CreateAsync(salary);
                    }
                    else
                    {
                        Fill(salary, row);
                        await unitOfWork.Salaries.EditAsync(salary);
                    }
                }

                return (true, "تم حساب الرواتب بنجاح", rows.Count);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Calculating the salaries for {Month}/{Year} failed", month, year);
                return (false, "حدث خطأ أثناء حساب الرواتب", 0);
            }
        }

        public async Task<(bool Success, string Message, SalarySlipVm? Slip)> GetSlipAsync(int id)
        {
            try
            {
                var salary = await unitOfWork.Salaries
                    .GetQueryable(tracked: false)
                    .Include(s => s.Employee)
                    .ThenInclude(e => e.Department)
                    .Include(s => s.Employee)
                    .ThenInclude(e => e.WorkInfo)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (salary is null)
                {
                    return (false, "سجل الراتب غير موجود", null);
                }

                var slip = new SalarySlipVm
                {
                    Id = salary.Id,
                    EmployeeName = salary.Employee.FullName ?? string.Empty,
                    Department = salary.Employee.Department?.Name ?? string.Empty,
                    Month = salary.Month,
                    Year = salary.Year,
                    BasicSalary = salary.Employee.WorkInfo?.Salary ?? 0,
                    AttendanceDays = salary.AttendanceDays,
                    AbsenceDays = salary.AbsenceDays,
                    ExtraHours = salary.ExtraHours,
                    DeductedHours = salary.DeductedHours,
                    BonusMoney = salary.BonusMoney,
                    DeductedMoney = salary.DeductedMoney,
                    NetSalary = salary.NetSalary,
                    HiringDate = salary.Employee.WorkInfo?.HiringDate ?? DateTime.MinValue
                };

                return (true, string.Empty, slip);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Loading the salary slip {SalaryId} failed", id);
                return (false, "حدث خطأ أثناء تحميل مفردات الراتب", null);
            }
        }

        // Default demo formula, not a payroll policy: the working days exclude the weekly
        // and official vacations and stop at today for the current month, the hourly rate is
        // the monthly salary over the working days and the scheduled hours, extra hours use
        // the extra multiplier and lateness or early leave uses the deduction multiplier.
        private async Task<List<SalaryRowVm>> CalculateAsync(int month, int year, string? employeeId)
        {
            IQueryable<Employee> query = unitOfWork.Employees
                .GetQueryable(tracked: false)
                .Include(e => e.Department)
                .Include(e => e.WorkInfo);

            if (!string.IsNullOrEmpty(employeeId))
            {
                query = query.Where(e => e.Id == employeeId);
            }

            var employees = await query.OrderBy(e => e.FullName).ToListAsync();

            var config = await unitOfWork.GeneralConfigurations.GetOneAsync(tracked: false);
            var weeklyDays = (await unitOfWork.WeeklyVacations.GetAsync(tracked: false))
                .Select(v => (int)v.Day)
                .ToHashSet();
            var officialDates = (await unitOfWork.OfficialVacations.GetAsync(tracked: false))
                .Where(v => v.Date.Month == month && v.Date.Year == year)
                .Select(v => v.Date.Date)
                .ToHashSet();
            var reports = await unitOfWork.DailyReports
                .GetQueryable(tracked: false)
                .Where(r => r.Date.Month == month && r.Date.Year == year)
                .ToListAsync();

            var workingDays = CountWorkingDays(month, year, weeklyDays, officialDates);
            var rows = new List<SalaryRowVm>();

            foreach (var employee in employees)
            {
                if (employee.WorkInfo is null)
                {
                    continue;
                }

                var employeeReports = reports.Where(r => r.EmployeeId == employee.Id).ToList();
                var attendanceDays = employeeReports.Select(r => r.Date.Date).Distinct().Count();
                var absenceDays = Math.Max(0, workingDays - attendanceDays);

                var scheduled = employee.WorkInfo.DepartureTime - employee.WorkInfo.ArrivalTime;
                double extraHours = 0;
                double deductedHours = 0;

                foreach (var report in employeeReports)
                {
                    var worked = report.DepartureTime - report.ArrivalTime;

                    if (worked > scheduled)
                    {
                        extraHours += (worked - scheduled).TotalHours;
                    }

                    if (report.ArrivalTime > employee.WorkInfo.ArrivalTime)
                    {
                        deductedHours += (report.ArrivalTime - employee.WorkInfo.ArrivalTime).TotalHours;
                    }

                    if (report.DepartureTime < employee.WorkInfo.DepartureTime)
                    {
                        deductedHours += (employee.WorkInfo.DepartureTime - report.DepartureTime).TotalHours;
                    }
                }

                var dailyHours = scheduled.TotalHours;
                var hourlyRate = dailyHours > 0 && workingDays > 0
                    ? employee.WorkInfo.Salary / (workingDays * dailyHours)
                    : 0;

                var bonus = extraHours * hourlyRate * (config?.ExtraHourMultiplier ?? 1);
                var deduction = deductedHours * hourlyRate * (config?.DeductionHourMultiplier ?? 1);
                var net = employee.WorkInfo.Salary + bonus - deduction;

                rows.Add(new SalaryRowVm
                {
                    EmployeeId = employee.Id,
                    EmployeeName = employee.FullName ?? string.Empty,
                    Department = employee.Department?.Name ?? string.Empty,
                    BasicSalary = Math.Round(employee.WorkInfo.Salary, 2),
                    AttendanceDays = attendanceDays,
                    AbsenceDays = absenceDays,
                    ExtraHours = Math.Round(extraHours, 2),
                    DeductedHours = Math.Round(deductedHours, 2),
                    BonusMoney = Math.Round(bonus, 2),
                    DeductedMoney = Math.Round(deduction, 2),
                    NetSalary = Math.Round(net, 2)
                });
            }

            return rows;
        }

        private static int CountWorkingDays(int month, int year, HashSet<int> weeklyDays, HashSet<DateTime> officialDates)
        {
            var daysInMonth = DateTime.DaysInMonth(year, month);
            var today = DateTime.Today;
            var lastDay = month == today.Month && year == today.Year ? today.Day : daysInMonth;
            var count = 0;

            for (var day = 1; day <= lastDay; day++)
            {
                var date = new DateTime(year, month, day);

                if (officialDates.Contains(date))
                {
                    continue;
                }

                if (weeklyDays.Contains(ToWeekDay(date.DayOfWeek)))
                {
                    continue;
                }

                count++;
            }

            return count;
        }

        private static int ToWeekDay(DayOfWeek day)
        {
            return day switch
            {
                DayOfWeek.Saturday => (int)WeekDays.Saturday,
                DayOfWeek.Sunday => (int)WeekDays.Sunday,
                DayOfWeek.Monday => (int)WeekDays.Monday,
                DayOfWeek.Tuesday => (int)WeekDays.Tuesday,
                DayOfWeek.Wednesday => (int)WeekDays.Wednesday,
                DayOfWeek.Thursday => (int)WeekDays.Thursday,
                _ => (int)WeekDays.Friday
            };
        }

        private static void Fill(Salary salary, SalaryRowVm row)
        {
            salary.NetSalary = row.NetSalary;
            salary.AttendanceDays = row.AttendanceDays;
            salary.AbsenceDays = row.AbsenceDays;
            salary.ExtraHours = (int)Math.Round(row.ExtraHours);
            salary.DeductedHours = (int)Math.Round(row.DeductedHours);
            salary.BonusMoney = row.BonusMoney;
            salary.DeductedMoney = row.DeductedMoney;
        }

        private async Task<List<StringOptionVm>> GetEmployeeOptionsAsync()
        {
            var employees = await unitOfWork.Employees.GetAsync(tracked: false, orderBy: e => e.OrderBy(x => x.FullName));

            return employees.Select(e => new StringOptionVm { Id = e.Id, Name = e.FullName ?? string.Empty }).ToList();
        }
    }
}
