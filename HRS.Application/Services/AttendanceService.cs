using ClosedXML.Excel;
using HRS.Application.Adjustments;
using HRS.Application.IRepositories;
using HRS.Application.IServices;
using HRS.Application.Paging;
using HRS.Application.ViewModels;
using HRS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HRS.Application.Services
{
    public class AttendanceService(
        IUnitOfWork unitOfWork, IBusinessClock clock,
        ILogger<AttendanceService> logger) : IAttendanceService
    {
        public async Task<(bool Success, string Message, PagedResultVm<AttendanceRowVm> Result)> SearchAsync(AttendanceSearchVm model, int page, int pageSize)
        {
            var empty = new PagedResultVm<AttendanceRowVm> { Page = 1, PageSize = pageSize };

            try
            {
                var validation = Validate(model);

                if (validation is not null)
                {
                    return (false, validation, empty);
                }

                var result = await Rows(BuildQuery(model)).ToPagedResultAsync(page, pageSize);

                if (result.TotalCount == 0)
                {
                    return (false, NoRowsMessage(model), empty);
                }

                return (true, string.Empty, result);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Searching the attendance failed");
                return (false, "حدث خطأ أثناء البحث في الحضور", empty);
            }
        }

        public async Task<(bool Success, string Message, DailyReportFormVm? Form)> GetFormAsync(int? id)
        {
            var form = new DailyReportFormVm { Date = clock.Today, Employees = await GetEmployeeOptionsAsync() };

            if (id is null)
            {
                return (true, string.Empty, form);
            }

            var report = await unitOfWork.DailyReports.GetOneAsync(expression: r => r.Id == id, tracked: false);

            if (report is null)
            {
                return (false, "السجل غير موجود", null);
            }

            form.Id = report.Id;
            form.EmployeeId = report.EmployeeId;
            form.Date = report.Date;
            form.ArrivalTime = report.ArrivalTime;
            form.DepartureTime = report.DepartureTime;

            return (true, string.Empty, form);
        }

        public async Task<(bool Success, string Message, TimeSpan? ArrivalTime, TimeSpan? DepartureTime)> GetScheduledTimesAsync(string? employeeId)
        {
            if (string.IsNullOrWhiteSpace(employeeId))
            {
                return (false, "من فضلك اختر الموظف", null, null);
            }

            var employee = await unitOfWork.Employees
                .GetOneAsync(expression: e => e.Id == employeeId, tracked: false);

            if (employee is null)
            {
                return (false, "الموظف غير موجود", null, null);
            }

            var workInfo = await unitOfWork.WorkInfos
                .GetOneAsync(expression: w => w.EmployeeId == employeeId, tracked: false);

            if (workInfo is null)
            {
                return (false, "لا يوجد ميعاد مسجل لهذا الموظف", null, null);
            }

            return (true, string.Empty, workInfo.ArrivalTime, workInfo.DepartureTime);
        }
        public async Task<(bool Success, string Message, int? Id)> SaveAsync(DailyReportFormVm model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.EmployeeId))
                {
                    return (false, "من فضلك اختر الموظف", null);
                }

                if (model.Date is null)
                {
                    return (false, "من فضلك ادخل تاريخ صحيح", null);
                }

                if (model.ArrivalTime is null || model.DepartureTime is null)
                {
                    return (false, "من فضلك ادخل مواعيد الحضور والانصراف", null);
                }

                if (model.ArrivalTime.Value >= model.DepartureTime.Value)
                {
                    return (false, "يجب أن يكون وقت الانصراف بعد وقت الحضور", null);
                }

                var date = model.Date.Value.Date;

                var duplicate = await unitOfWork.DailyReports.GetOneAsync(
                    expression: r => r.EmployeeId == model.EmployeeId && r.Date == date && r.Id != model.Id,
                    tracked: false);

                if (duplicate is not null)
                {
                    return (false, "يوجد سجل حضور لهذا الموظف في هذا التاريخ بالفعل", null);
                }

                if (model.Id > 0)
                {
                    var report = await unitOfWork.DailyReports.GetOneAsync(expression: r => r.Id == model.Id);

                    if (report is null)
                    {
                        return (false, "السجل غير موجود", null);
                    }

                    report.EmployeeId = model.EmployeeId;
                    report.Date = date;
                    report.ArrivalTime = model.ArrivalTime.Value;
                    report.DepartureTime = model.DepartureTime.Value;
                    await unitOfWork.DailyReports.EditAsync(report);

                    return (true, "تم تعديل السجل بنجاح", report.Id);
                }

                var newReport = new DailyReport
                {
                    EmployeeId = model.EmployeeId,
                    Date = date,
                    ArrivalTime = model.ArrivalTime.Value,
                    DepartureTime = model.DepartureTime.Value
                };

                await unitOfWork.DailyReports.CreateAsync(newReport);

                return (true, "تم إضافة السجل بنجاح", newReport.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Saving the attendance record failed");
                return (false, "حدث خطأ أثناء حفظ السجل", null);
            }
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            try
            {
                var report = await unitOfWork.DailyReports.GetOneAsync(expression: r => r.Id == id);

                if (report is null)
                {
                    return (false, "السجل غير موجود");
                }

                await unitOfWork.DailyReports.DeleteAsync(report);

                return (true, "تم حذف السجل بنجاح");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Deleting the attendance record {ReportId} failed", id);
                return (false, "حدث خطأ أثناء حذف السجل");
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
                    return (false, "الملف لا يحتوي على أوراق عمل", 0);
                }

                var employees = await unitOfWork.Employees.GetQueryable(tracked: false).ToListAsync();
                var existing = await unitOfWork.DailyReports.GetQueryable(tracked: false).ToListAsync();

                var reports = new List<DailyReport>();
                var skipped = 0;
                var invalid = 0;
                var duplicates = 0;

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
                        invalid++;
                        continue;
                    }

                    if (arrival >= departure)
                    {
                        skipped++;
                        invalid++;
                        continue;
                    }

                    var day = date.Date;

                    if (existing.Any(r => r.EmployeeId == employee.Id && r.Date == day) ||
                        reports.Any(r => r.EmployeeId == employee.Id && r.Date == day))
                    {
                        skipped++;
                        duplicates++;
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
                    if (duplicates > 0 && invalid == 0)
                    {
                        return (true, "كل الصفوف موجودة بالفعل، لم يتم استيراد سجلات جديدة", 0);
                    }

                    return (false, "لا توجد صفوف صحيحة في الملف", 0);
                }

                await unitOfWork.DailyReports.CreateAllAsync(reports);

                var message = skipped > 0
                    ? $"تم استيراد {reports.Count} سجل، وتم تجاهل {skipped} صف"
                    : $"تم استيراد {reports.Count} سجل";

                return (true, message, reports.Count);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Importing the attendance file failed");
                return (false, "حدث خطأ أثناء قراءة الملف", 0);
            }
        }

        public async Task<(bool Success, string Message, byte[]? File, string FileName)> ExportAsync(AttendanceSearchVm model)
        {
            try
            {
                var validation = Validate(model);

                if (validation is not null)
                {
                    return (false, validation, null, string.Empty);
                }

                var rows = await Rows(BuildQuery(model)).ToListAsync();

                if (rows.Count == 0)
                {
                    return (false, NoRowsMessage(model), null, string.Empty);
                }

                using var workbook = new XLWorkbook();
                var sheet = workbook.Worksheets.Add("Attendance");

                sheet.Cell(1, 1).Value = "الموظف";
                sheet.Cell(1, 2).Value = "التاريخ";
                sheet.Cell(1, 3).Value = "Arrival";
                sheet.Cell(1, 4).Value = "Departure";
                sheet.Cell(1, 5).Value = "القسم";

                var header = sheet.Range(1, 1, 1, 5);
                header.Style.Font.Bold = true;

                var rowIndex = 2;

                foreach (var row in rows)
                {
                    sheet.Cell(rowIndex, 1).Value = row.EmployeeName;
                    sheet.Cell(rowIndex, 2).Value = row.Date.ToString("yyyy-MM-dd");
                    sheet.Cell(rowIndex, 3).Value = row.ArrivalTime;
                    sheet.Cell(rowIndex, 4).Value = row.DepartureTime;
                    sheet.Cell(rowIndex, 5).Value = row.DepartmentName;
                    sheet.Cell(rowIndex, 3).Style.DateFormat.Format = "h:mm AM/PM";
                    sheet.Cell(rowIndex, 4).Style.DateFormat.Format = "h:mm AM/PM";
                    rowIndex++;
                }

                sheet.Columns().AdjustToContents();

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);

                return (true, string.Empty, stream.ToArray(), "attendance.xlsx");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Exporting the attendance failed");
                return (false, "حدث خطأ أثناء تصدير الحضور", null, string.Empty);
            }
        }

        public (bool Success, string Message, byte[]? File, string FileName) Template()
        {
            try
            {
                using var workbook = new XLWorkbook();
                var sheet = workbook.Worksheets.Add("Attendance");

                sheet.Cell(1, 1).Value = "الموظف";
                sheet.Cell(1, 2).Value = "التاريخ";
                sheet.Cell(1, 3).Value = "الحضور";
                sheet.Cell(1, 4).Value = "الانصراف";

                var header = sheet.Range(1, 1, 1, 4);
                header.Style.Font.Bold = true;

                sheet.Cell(2, 1).Value = "example.user";
                sheet.Cell(2, 2).Value = clock.Today;
                sheet.Cell(2, 3).Value = new TimeSpan(9, 0, 0);
                sheet.Cell(2, 4).Value = new TimeSpan(17, 0, 0);
                sheet.Cell(2, 2).Style.DateFormat.Format = "yyyy-mm-dd";
                sheet.Cell(2, 3).Style.DateFormat.Format = "hh:mm";
                sheet.Cell(2, 4).Style.DateFormat.Format = "hh:mm";
                sheet.Row(2).Style.Font.Italic = true;

                var exampleNote = sheet.Cell(1, 6);
                exampleNote.Value = "الصف الثاني مثال فقط: امسحه أو استبدله ببيانات الموظفين قبل الاستيراد.";
                exampleNote.Style.Font.FontColor = XLColor.FromHtml("#6c757d");
                exampleNote.Style.Alignment.WrapText = true;

                sheet.Columns(1, 4).AdjustToContents();
                sheet.Column(6).Width = 55;

                var guide = workbook.Worksheets.Add("تعليمات");
                string[] lines =
                [
                    "طريقة استخدام قالب استيراد الحضور والانصراف",
                    "العمود الأول (الموظف): اسم المستخدم أو البريد الإلكتروني أو الاسم الكامل كما هو مسجل في شاشة الموظفين.",
                    "العمود الثاني (التاريخ): تاريخ الحضور، مثال 2026-01-01.",
                    "العمود الثالث (الحضور): وقت الحضور بنظام 24 ساعة، مثال 09:00.",
                    "العمود الرابع (الانصراف): وقت الانصراف بنظام 24 ساعة، ويجب أن يكون بعد وقت الحضور.",
                    "الصف الأول عناوين الأعمدة ولا يتم استيراده.",
                    "لا يمكن تسجيل أكثر من سجل حضور واحد للموظف في نفس اليوم، والصفوف المكررة يتم تجاهلها.",
                    "الصفوف التي بها موظف غير موجود أو تاريخ أو وقت غير صالح يتم تجاهلها ويظهر عددها في رسالة الاستيراد."
                ];

                for (var index = 0; index < lines.Length; index++)
                {
                    var cell = guide.Cell(index + 1, 1);
                    cell.Value = lines[index];
                    cell.Style.Alignment.WrapText = true;
                    cell.Style.Font.Bold = index == 0;
                }

                guide.Column(1).Width = 110;

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);

                return (true, string.Empty, stream.ToArray(), "attendance-template.xlsx");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Building the attendance import template failed");
                return (false, "حدث خطأ أثناء تجهيز قالب الاستيراد", null, string.Empty);
            }
        }

        private async Task<List<StringOptionVm>> GetEmployeeOptionsAsync()
        {
            var employees = await unitOfWork.Employees.GetAsync(tracked: false, orderBy: e => e.OrderBy(x => x.FullName));

            return employees
                .Select(e => new StringOptionVm { Id = e.Id, Name = e.FullName ?? string.Empty })
                .ToList();
        }

        private static string? Validate(AttendanceSearchVm model)
        {
            if (!model.HasFilters)
            {
                return "هذه الحقول مطلوبة";
            }

            if (model.From is not null && model.To is not null && model.From.Value.Date > model.To.Value.Date)
            {
                return "من فضلك ادخل تاريخ صحيح";
            }

            return null;
        }

        private static string NoRowsMessage(AttendanceSearchVm model)
        {
            return string.IsNullOrWhiteSpace(model.EmployeeName)
                ? "لا يوجد حضور في هذه الفترة"
                : "من فضلك ادخل اسم موظف صالح";
        }

        private IQueryable<DailyReport> BuildQuery(AttendanceSearchVm model)
        {
            var query = unitOfWork.DailyReports.GetQueryable(tracked: false);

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

            return query;
        }

        private static IQueryable<AttendanceRowVm> Rows(IQueryable<DailyReport> query)
        {
            return query
                .OrderByDescending(r => r.Date)
                .ThenBy(r => r.Employee.FullName)
                .ThenBy(r => r.Id)
                .Select(r => new AttendanceRowVm
                {
                    Id = r.Id,
                    EmployeeName = r.Employee.FullName ?? string.Empty,
                    DepartmentName = r.Employee.Department.Name,
                    Date = r.Date,
                    ArrivalTime = r.ArrivalTime,
                    DepartureTime = r.DepartureTime
                });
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
