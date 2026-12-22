using HRS.Application.IServices;
using HRS.Application.ViewModels;
using HRS.Authorization;
using HRS.Domain.Constants;
using HRS.Domain.Enums;
using HRS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace HRS.Controllers
{
    [Authorize]
    public class AttendanceController(
        IAttendanceService attendanceService,
        IDepartmentService departmentService) : Controller
    {
        private const int PageSize = 10;

        [Permission(Pages.Attendance, PageAction.View)]
        public async Task<IActionResult> Index(AttendanceSearchVm model)
        {
            model.Departments = (await departmentService.GetDepartmentsAsync()).Departments;

            if (!model.HasFilters)
            {
                return View(model);
            }

            var result = await attendanceService.SearchAsync(model, model.Page, PageSize);

            model.Rows = result.Result.Items;
            model.Page = result.Result.Page;
            model.TotalPages = result.Result.TotalPages;
            model.TotalCount = result.Result.TotalCount;

            var pager = PagerVm.Create(model.Page, PageSize, model.TotalCount, nameof(Index), "Attendance", "سجل حضور");
            pager.Route["employeeName"] = model.EmployeeName;
            pager.Route["departmentId"] = model.DepartmentId?.ToString();
            pager.Route["from"] = model.From?.ToString("yyyy-MM-dd");
            pager.Route["to"] = model.To?.ToString("yyyy-MM-dd");
            ViewData["Pager"] = pager;

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            return View(model);
        }

        [Permission(Pages.Attendance, PageAction.View)]
        public async Task<IActionResult> Export(AttendanceSearchVm model)
        {
            var result = await attendanceService.ExportAsync(model);

            if (!result.Success || result.File is null)
            {
                TempData["Error"] = result.Message;

                return RedirectToAction(nameof(Index), new
                {
                    employeeName = model.EmployeeName,
                    departmentId = model.DepartmentId,
                    from = model.From?.ToString("yyyy-MM-dd"),
                    to = model.To?.ToString("yyyy-MM-dd")
                });
            }

            return File(result.File, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", result.FileName);
        }

        [HttpGet]
        [Permission(Pages.Attendance, PageAction.View)]
        public async Task<IActionResult> ScheduledTimes(string? employeeId)
        {
            var result = await attendanceService.GetScheduledTimesAsync(employeeId);

            if (!result.Success || result.ArrivalTime is null || result.DepartureTime is null)
            {
                var message = string.IsNullOrWhiteSpace(result.Message)
                    ? "تعذر قراءة ميعاد الموظف"
                    : result.Message;

                return Json(new { success = false, message });
            }

            return Json(new
            {
                success = true,
                arrivalTime = result.ArrivalTime.Value.ToString(@"hh\:mm", CultureInfo.InvariantCulture),
                departureTime = result.DepartureTime.Value.ToString(@"hh\:mm", CultureInfo.InvariantCulture)
            });
        }

        [Permission(Pages.Attendance, PageAction.Add)]
        public async Task<IActionResult> Create()
        {
            var result = await attendanceService.GetFormAsync(null);

            if (!result.Success || result.Form is null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View("Form", result.Form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Attendance, PageAction.Add)]
        public async Task<IActionResult> Create(DailyReportFormVm model)
        {
            if (!ModelState.IsValid)
            {
                await FillEmployeesAsync(model);
                return View("Form", model);
            }

            var result = await attendanceService.SaveAsync(model);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                await FillEmployeesAsync(model);
                return View("Form", model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [Permission(Pages.Attendance, PageAction.Edit)]
        public async Task<IActionResult> Edit(int id)
        {
            var result = await attendanceService.GetFormAsync(id);

            if (!result.Success || result.Form is null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View("Form", result.Form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Attendance, PageAction.Edit)]
        public async Task<IActionResult> Edit(DailyReportFormVm model)
        {
            if (!ModelState.IsValid)
            {
                await FillEmployeesAsync(model);
                return View("Form", model);
            }

            var result = await attendanceService.SaveAsync(model);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                await FillEmployeesAsync(model);
                return View("Form", model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Attendance, PageAction.Delete)]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await attendanceService.DeleteAsync(id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }

        [Permission(Pages.Attendance, PageAction.Add)]
        public IActionResult Template()
        {
            var result = attendanceService.Template();

            if (!result.Success || result.File is null)
            {
                TempData["Error"] = result.Message;

                return RedirectToAction(nameof(Index));
            }

            return File(result.File, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", result.FileName);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Attendance, PageAction.Add)]
        public async Task<IActionResult> Import(IFormFile? file)
        {
            if (file is null || file.Length == 0)
            {
                TempData["Error"] = "من فضلك اختر ملف Excel";
                return RedirectToAction(nameof(Index));
            }

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            var result = await attendanceService.ImportAsync(stream);

            var channel = !result.Success ? "Error" : result.Count == 0 ? "Warning" : "Success";
            TempData[channel] = result.Message;

            return RedirectToAction(nameof(Index));
        }

        private async Task FillEmployeesAsync(DailyReportFormVm model)
        {
            var form = await attendanceService.GetFormAsync(null);
            model.Employees = form.Form?.Employees ?? [];
        }
    }
}
