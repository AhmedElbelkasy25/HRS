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

                var calculated = await CalculateAsync(model.Month, model.Year, employeeId);

                await RefreshAsync(model.Month, model.Year, calculated);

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
                    AbsenceDeduction = await GetAbsenceDeductionAsync(salary),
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

        // the slip is printed from the stored salary row, so the absence part of the deduction is
        // rebuilt from the same daily rate the report used
        private async Task<double> GetAbsenceDeductionAsync(Salary salary)
        {
            var workInfo = salary.Employee?.WorkInfo;

            if (workInfo is null || salary.AbsenceDays <= 0)
            {
                return 0;
            }

            var weeklyDays = (await unitOfWork.WeeklyVacations.GetAsync(tracked: false))
                .Select(v => (int)v.Day)
                .ToHashSet();
            var officialDates = (await unitOfWork.OfficialVacations.GetAsync(tracked: false))
                .Where(v => v.Date.Month == salary.Month && v.Date.Year == salary.Year)
                .Select(v => v.Date.Date)
                .ToHashSet();

            var workingDays = CountWorkingDays(salary.Month, salary.Year, weeklyDays, officialDates);
            var dailyHours = Math.Max(0, (workInfo.DepartureTime - workInfo.ArrivalTime).TotalHours);

            if (workingDays <= 0 || dailyHours <= 0)
            {
                return 0;
            }

            var hourlyRate = workInfo.Salary / (workingDays * dailyHours);

            return Math.Round(salary.AbsenceDays * dailyHours * hourlyRate, 2);
        }

        // demo formula, not a payroll policy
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

            var workingDates = WorkingDates(month, year, weeklyDays, officialDates);
            var workingDays = workingDates.Count;
            var today = DateTime.Today;
            var rows = new List<SalaryRowVm>();

            foreach (var employee in employees)
            {
                if (employee.WorkInfo is null)
                {
                    continue;
                }

                var employeeReports = reports.Where(r => r.EmployeeId == employee.Id).ToList();

                // only working days count, so a weekend record does not cancel an absence day
                var attendanceDays = employeeReports
                    .Select(r => r.Date.Date)
                    .Distinct()
                    .Count(workingDates.Contains);

                // a working day is absent when it has no attendance record, but only for days that have
                // already passed and only from the hiring date, so the current month is not charged for
                // days that did not happen yet
                var hiredOn = employee.WorkInfo.HiringDate == DateTime.MinValue
                    ? new DateTime(year, month, 1)
                    : employee.WorkInfo.HiringDate.Date;

                var payableDays = workingDates.Count(date => date >= hiredOn && date <= today);
                var absenceDays = Math.Max(0, payableDays - attendanceDays);

                var scheduled = employee.WorkInfo.DepartureTime - employee.WorkInfo.ArrivalTime;
                double extraHours = 0;
                double deductedHours = 0;

                foreach (var report in employeeReports)
                {
                    // extra hours are the time worked after the shift end, deduction is lateness and early leave
                    if (report.DepartureTime > employee.WorkInfo.DepartureTime)
                    {
                        extraHours += (report.DepartureTime - employee.WorkInfo.DepartureTime).TotalHours;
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

                var dailyHours = Math.Max(0, scheduled.TotalHours);
                var hourlyRate = dailyHours > 0 && workingDays > 0
                    ? employee.WorkInfo.Salary / (workingDays * dailyHours)
                    : 0;

                var bonus = extraHours * hourlyRate * (config?.ExtraHourMultiplier ?? 1);
                var latenessDeduction = deductedHours * hourlyRate * (config?.DeductionHourMultiplier ?? 1);

                // an absent day is worth that employee's own scheduled hours at the same hourly rate,
                // so a full month of absence takes the whole basic salary
                var absenceDeduction = absenceDays * dailyHours * hourlyRate;
                var deduction = latenessDeduction + absenceDeduction;
                var net = employee.WorkInfo.Salary + bonus - deduction;

                rows.Add(new SalaryRowVm
                {
                    EmployeeId = employee.Id,
                    EmployeeName = employee.FullName ?? string.Empty,
                    Department = employee.Department?.Name ?? string.Empty,
                    BasicSalary = Math.Round(employee.WorkInfo.Salary, 2),
                    AttendanceDays = attendanceDays,
                    AbsenceDays = absenceDays,
                    ExtraHours = extraHours,
                    DeductedHours = deductedHours,
                    BonusMoney = Math.Round(bonus, 2),
                    AbsenceDeduction = Math.Round(absenceDeduction, 2),
                    DeductedMoney = Math.Round(deduction, 2),
                    NetSalary = Math.Round(net, 2)
                });
            }

            return rows;
        }

        private static HashSet<DateTime> WorkingDates(int month, int year, HashSet<int> weeklyDays, HashSet<DateTime> officialDates)
        {
            var daysInMonth = DateTime.DaysInMonth(year, month);
            var dates = new HashSet<DateTime>();

            for (var day = 1; day <= daysInMonth; day++)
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

                dates.Add(date);
            }

            return dates;
        }

        private static int CountWorkingDays(int month, int year, HashSet<int> weeklyDays, HashSet<DateTime> officialDates)
        {
            return WorkingDates(month, year, weeklyDays, officialDates).Count;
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

        private async Task RefreshAsync(int month, int year, List<SalaryRowVm> rows)
        {
            var stored = (await unitOfWork.Salaries.GetAsync(
                expression: s => s.Month == month && s.Year == year)).ToList();

            if (stored.Count == 0)
            {
                return;
            }

            var changed = false;

            foreach (var row in rows)
            {
                var salary = stored.FirstOrDefault(s => s.EmployeeId == row.EmployeeId);

                if (salary is null)
                {
                    continue;
                }

                row.Id = salary.Id;

                if (Fill(salary, row))
                {
                    changed = true;
                }
            }

            if (changed)
            {
                await unitOfWork.CommitAsync();
            }
        }

        private static bool Fill(Salary salary, SalaryRowVm row)
        {
            if (salary.NetSalary == row.NetSalary &&
                salary.AttendanceDays == row.AttendanceDays &&
                salary.AbsenceDays == row.AbsenceDays &&
                salary.ExtraHours == row.ExtraHours &&
                salary.DeductedHours == row.DeductedHours &&
                salary.BonusMoney == row.BonusMoney &&
                salary.DeductedMoney == row.DeductedMoney)
            {
                return false;
            }

            salary.NetSalary = row.NetSalary;
            salary.AttendanceDays = row.AttendanceDays;
            salary.AbsenceDays = row.AbsenceDays;
            salary.ExtraHours = row.ExtraHours;
            salary.DeductedHours = row.DeductedHours;
            salary.BonusMoney = row.BonusMoney;
            salary.DeductedMoney = row.DeductedMoney;

            return true;
        }

        private async Task<List<StringOptionVm>> GetEmployeeOptionsAsync()
        {
            var employees = await unitOfWork.Employees.GetAsync(tracked: false, orderBy: e => e.OrderBy(x => x.FullName));

            return employees.Select(e => new StringOptionVm { Id = e.Id, Name = e.FullName ?? string.Empty }).ToList();
        }
    }
}
