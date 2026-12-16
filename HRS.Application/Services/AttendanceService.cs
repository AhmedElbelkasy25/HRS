using ClosedXML.Excel;
using HRS.Application.IRepositories;
using HRS.Application.IServices;
using HRS.Application.ViewModels;
using HRS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HRS.Application.Services
{
    public class AttendanceService(
        IUnitOfWork unitOfWork,
        ILogger<AttendanceService> logger) : IAttendanceService
    {
        public async Task<(bool Success, string Message, PagedResultVm<AttendanceRowVm> Result)> SearchAsync(AttendanceSearchVm model, int page, int pageSize)
        {
            var empty = new PagedResultVm<AttendanceRowVm> { Page = 1, PageSize = pageSize };

            try
            {
                if (!model.HasFilters)
                {
                    return (false, "هذه الحقول مطلوبة", empty);
                }

                if (model.From is not null && model.To is not null && model.From.Value.Date > model.To.Value.Date)
                {
                    return (false, "من فضلك ادخل تاريخ صحيح", empty);
                }

                var query = unitOfWork.DailyReports
                    .GetQueryable(tracked: false);

                if (!string.IsNullOrWhiteSpace(model.EmployeeName))
                {
                    var name = model.EmployeeName.Trim();

                    query = query.Where(r =>
                        (r.Employee.FullName != null && r.Employee.FullName.Contains(name)) ||
                        (r.Employee.UserName != null && r.Employee.UserName.Contains(name)));
                }

                if (model.DepartmentId is not null)
                {
                    query = query.Where(r => r.Employee.DepartmentId == model.DepartmentId);
                }

                if (model.From is not null)
                {
                    query = query.Where(r => r.Date >= model.From.Value.Date);
                }

                if (model.To is not null)
                {
                    query = query.Where(r => r.Date <= model.To.Value.Date);
                }

                var totalCount = await query.CountAsync();

                if (totalCount == 0 && !string.IsNullOrWhiteSpace(model.EmployeeName))
                {
                    return (false, "من فضلك ادخل اسم موظف صالح", empty);
                }

                if (totalCount == 0)
                {
                    return (false, "There is no attendance in this period", empty);
                }

                var currentPage = page < 1 ? 1 : page;

                var items = await query
                    .OrderByDescending(r => r.Date)
                    .ThenBy(r => r.Employee.FullName)
                    .Skip((currentPage - 1) * pageSize)
                    .Take(pageSize)
                    .Select(r => new AttendanceRowVm
                    {
                        Id = r.Id,
                        EmployeeName = r.Employee.FullName ?? string.Empty,
                        DepartmentName = r.Employee.Department.Name,
                        Date = r.Date,
                        ArrivalTime = r.ArrivalTime,
                        DepartureTime = r.DepartureTime
                    })
                    .ToListAsync();

                var result = new PagedResultVm<AttendanceRowVm>
                {
                    Items = items,
                    Page = currentPage,
                    PageSize = pageSize,
                    TotalCount = totalCount
                };

                return (true, string.Empty, result);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Searching the attendance failed");
                return (false, "Something went wrong while searching the attendance", empty);
            }
        }

        public async Task<(bool Success, string Message, DailyReportFormVm? Form)> GetFormAsync(int? id)
        {
            var form = new DailyReportFormVm { Employees = await GetEmployeeOptionsAsync() };

            if (id is null)
            {
                return (true, string.Empty, form);
            }

            var report = await unitOfWork.DailyReports.GetOneAsync(expression: r => r.Id == id, tracked: false);

            if (report is null)
            {
                return (false, "Record not found", null);
            }

            form.Id = report.Id;
            form.EmployeeId = report.EmployeeId;
            form.Date = report.Date;
            form.ArrivalTime = report.ArrivalTime;
            form.DepartureTime = report.DepartureTime;

            return (true, string.Empty, form);
        }

        public async Task<(bool Success, string Message, int? Id)> SaveAsync(DailyReportFormVm model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.EmployeeId))
                {
                    return (false, "Please select the employee", null);
                }

                if (model.Date is null)
                {
                    return (false, "Please enter a valid date", null);
                }

                if (model.ArrivalTime is null || model.DepartureTime is null)
                {
                    return (false, "Please enter the arrival and departure time", null);
                }

                if (model.ArrivalTime.Value >= model.DepartureTime.Value)
                {
                    return (false, "The departure time must be after the arrival time", null);
                }

                var date = model.Date.Value.Date;

                var duplicate = await unitOfWork.DailyReports.GetOneAsync(
                    expression: r => r.EmployeeId == model.EmployeeId && r.Date == date && r.Id != model.Id,
                    tracked: false);

                if (duplicate is not null)
                {
                    return (false, "This employee already has a record on this date", null);
                }

                if (model.Id > 0)
                {
                    var report = await unitOfWork.DailyReports.GetOneAsync(expression: r => r.Id == model.Id);

                    if (report is null)
                    {
                        return (false, "Record not found", null);
                    }

                    report.EmployeeId = model.EmployeeId;
                    report.Date = date;
                    report.ArrivalTime = model.ArrivalTime.Value;
                    report.DepartureTime = model.DepartureTime.Value;
                    await unitOfWork.DailyReports.EditAsync(report);

                    return (true, "Record updated successfully", report.Id);
                }

                var newReport = new DailyReport
                {
                    EmployeeId = model.EmployeeId,
                    Date = date,
                    ArrivalTime = model.ArrivalTime.Value,
                    DepartureTime = model.DepartureTime.Value
                };

                await unitOfWork.DailyReports.CreateAsync(newReport);

                return (true, "Record added successfully", newReport.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Saving the attendance record failed");
                return (false, "Something went wrong while saving the record", null);
            }
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            try
            {
                var report = await unitOfWork.DailyReports.GetOneAsync(expression: r => r.Id == id);

                if (report is null)
                {
                    return (false, "Record not found");
                }

                await unitOfWork.DailyReports.DeleteAsync(report);

                return (true, "Record deleted successfully");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Deleting the attendance record {ReportId} failed", id);
                return (false, "Something went wrong while deleting the record");
            }
        }

        public async Task<(bool Success, string Message, int Count)> ImportAsync(Stream stream)
        {
            try
            {
                using var workbook = new XLWorkbook(stream);
                var sheet = workbook.Worksheets.FirstOrDefault();

                if (sheet is null)
                {
                    return (false, "The file has no sheets", 0);
                }

                var employees = await unitOfWork.Employees.GetQueryable(tracked: false).ToListAsync();
                var existing = await unitOfWork.DailyReports.GetQueryable(tracked: false).ToListAsync();

                var reports = new List<DailyReport>();
                var skipped = 0;

                foreach (var row in sheet.RowsUsed().Skip(1))
                {
                    var key = row.Cell(1).GetString().Trim();

                    if (string.IsNullOrWhiteSpace(key))
                    {
                        continue;
                    }

                    var employee = employees.FirstOrDefault(e =>
                        string.Equals(e.UserName, key, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(e.Email, key, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(e.FullName, key, StringComparison.OrdinalIgnoreCase));

                    if (employee is null || !TryReadDate(row.Cell(2), out var date) ||
                        !TryReadTime(row.Cell(3), out var arrival) || !TryReadTime(row.Cell(4), out var departure))
                    {
                        skipped++;
                        continue;
                    }

                    if (arrival >= departure)
                    {
                        skipped++;
                        continue;
                    }

                    var day = date.Date;

                    if (existing.Any(r => r.EmployeeId == employee.Id && r.Date == day) ||
                        reports.Any(r => r.EmployeeId == employee.Id && r.Date == day))
                    {
                        skipped++;
                        continue;
                    }

                    reports.Add(new DailyReport
                    {
                        EmployeeId = employee.Id,
                        Date = day,
                        ArrivalTime = arrival,
                        DepartureTime = departure
                    });
                }

                if (reports.Count == 0)
                {
                    return (false, "No valid rows were found in the file", 0);
                }

                await unitOfWork.DailyReports.CreateAllAsync(reports);

                var message = skipped > 0
                    ? $"{reports.Count} records imported, {skipped} rows skipped"
                    : $"{reports.Count} records imported";

                return (true, message, reports.Count);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Importing the attendance file failed");
                return (false, "Something went wrong while reading the file", 0);
            }
        }

        public async Task<(bool Success, string Message, byte[]? File, string FileName)> ExportAsync(AttendanceSearchVm model)
        {
            var search = await SearchAsync(model, 1, 5000);

            if (!search.Success)
            {
                return (false, search.Message, null, string.Empty);
            }

            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Attendance");

            sheet.Cell(1, 1).Value = "Employee";
            sheet.Cell(1, 2).Value = "Department";
            sheet.Cell(1, 3).Value = "Date";
            sheet.Cell(1, 4).Value = "Arrival";
            sheet.Cell(1, 5).Value = "Departure";

            var header = sheet.Range(1, 1, 1, 5);
            header.Style.Font.Bold = true;

            var rowIndex = 2;

            foreach (var row in search.Result.Items)
            {
                sheet.Cell(rowIndex, 1).Value = row.EmployeeName;
                sheet.Cell(rowIndex, 2).Value = row.DepartmentName;
                sheet.Cell(rowIndex, 3).Value = row.Date.ToString("yyyy-MM-dd");
                sheet.Cell(rowIndex, 4).Value = row.ArrivalTime.ToString(@"hh\:mm");
                sheet.Cell(rowIndex, 5).Value = row.DepartureTime.ToString(@"hh\:mm");
                rowIndex++;
            }

            sheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            return (true, string.Empty, stream.ToArray(), "attendance.xlsx");
        }

        private async Task<List<StringOptionVm>> GetEmployeeOptionsAsync()
        {
            var employees = await unitOfWork.Employees.GetAsync(tracked: false, orderBy: e => e.OrderBy(x => x.FullName));

            return employees
                .Select(e => new StringOptionVm { Id = e.Id, Name = e.FullName ?? string.Empty })
                .ToList();
        }

        private static bool TryReadDate(IXLCell cell, out DateTime value)
        {
            if (cell.TryGetValue(out value))
            {
                return true;
            }

            return DateTime.TryParse(cell.GetString(), out value);
        }

        private static bool TryReadTime(IXLCell cell, out TimeSpan value)
        {
            if (cell.TryGetValue(out value))
            {
                return true;
            }

            if (cell.TryGetValue(out DateTime dateTime))
            {
                value = dateTime.TimeOfDay;
                return true;
            }

            return TimeSpan.TryParse(cell.GetString(), out value);
        }
    }
}
