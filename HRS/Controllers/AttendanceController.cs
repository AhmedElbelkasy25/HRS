using HRS.Application.IServices;
using HRS.Application.ViewModels;
using HRS.Authorization;
using HRS.Domain.Constants;
using HRS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRS.Controllers
{
    [Authorize]
    public class AttendanceController(
        IAttendanceService attendanceService,
        IDepartmentService departmentService) : Controller
    {
        [Permission(Pages.Attendance, PageAction.View)]
        public async Task<IActionResult> Index()
        {
            var model = new AttendanceSearchVm
            {
                Departments = (await departmentService.GetDepartmentsAsync()).Departments
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Attendance, PageAction.View)]
        public async Task<IActionResult> Search(AttendanceSearchVm model)
        {
            var result = await attendanceService.SearchAsync(model);

            model.Searched = true;
            model.Rows = result.Rows;
            model.Departments = (await departmentService.GetDepartmentsAsync()).Departments;

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            return View("Index", model);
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Attendance, PageAction.Add)]
        public async Task<IActionResult> Import(IFormFile? file)
        {
            if (file is null || file.Length == 0)
            {
                TempData["Error"] = "Please choose an Excel file";
                return RedirectToAction(nameof(Index));
            }

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            var result = await attendanceService.ImportAsync(stream);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Attendance, PageAction.View)]
        public async Task<IActionResult> Export(AttendanceSearchVm model)
        {
            var result = await attendanceService.ExportAsync(model);

            if (!result.Success || result.File is null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return File(result.File, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", result.FileName);
        }

        private async Task FillEmployeesAsync(DailyReportFormVm model)
        {
            var form = await attendanceService.GetFormAsync(null);
            model.Employees = form.Form?.Employees ?? [];
        }
    }
}
