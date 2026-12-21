using FluentValidation;
using HRS.Application.Adjustments;
using HRS.Application.IServices;
using HRS.Application.ViewModels;
using HRS.Authorization;
using HRS.Domain.Constants;
using HRS.Domain.Enums;
using HRS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRS.Controllers
{
    [Authorize]
    public class EmployeesController(
        IEmployeeService employeeService,
        IPermissionService permissionService, IValidator<EmployeeFormVm> employeeFormValidator) : Controller
    {
        private const int PageSize = 10;
        private const int LookupLimit = 20;
        private readonly IValidator<EmployeeFormVm> _employeeFormValidator = employeeFormValidator;

        [Permission(Pages.Employees, PageAction.View)]
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            var result = await employeeService.GetEmployeesAsync(search, page, PageSize);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            var pager = PagerVm.Create(result.Employees.Page, PageSize, result.Employees.TotalCount, nameof(Index), "Employees", "موظف");

            ViewData["Search"] = search;
            ViewData["Pager"] = pager;

            return View(result.Employees.Items);
        }

        [HttpGet]
        public async Task<IActionResult> Lookup(string? term)
        {
            var userName = User.Identity?.Name;

            var allowed =
                await permissionService.CanAsync(userName, Pages.Employees, PageAction.View) ||
                await permissionService.CanAsync(userName, Pages.Attendance, PageAction.View) ||
                await permissionService.CanAsync(userName, Pages.Salaries, PageAction.View);

            if (!allowed)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            var result = await employeeService.LookupEmployeesAsync(term, LookupLimit);

            var options = (result.Employees ?? [])
                .Select(employee => new { id = employee.Id, text = employee.FullName });

            return Json(options);
        }

        [Permission(Pages.Employees, PageAction.Add)]
        public async Task<IActionResult> Create()
        {
            var result = await employeeService.GetEmployeeFormAsync(null);

            if (!result.Success || result.Form is null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View("Form", result.Form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Employees, PageAction.Add)]
        public async Task<IActionResult> Create(EmployeeFormVm model)
        {
            await ApplyFormValidationAsync(model);
            if (!ModelState.IsValid)
            {
                await FillDepartmentsAsync(model);
                return View("Form", model);
            }

            var result = await employeeService.CreateEmployeeAsync(model);

            if (!result.Success)
            {
                ModelState.AddModelError(result.Field ?? string.Empty, result.Message);
                await FillDepartmentsAsync(model);
                return View("Form", model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [Permission(Pages.Employees, PageAction.Edit)]
        public async Task<IActionResult> Edit(string id)
        {
            var result = await employeeService.GetEmployeeFormAsync(id);

            if (!result.Success || result.Form is null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View("Form", result.Form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Employees, PageAction.Edit)]
        public async Task<IActionResult> Edit(string id,EmployeeFormVm model)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                TempData["Error"] = "الموظف غير موجود";
                return RedirectToAction(nameof(Index));
            }

            model.Id = id;
            await ApplyFormValidationAsync(model);
            if (!ModelState.IsValid)
            {
                await FillDepartmentsAsync(model);
                return View("Form", model);
            }

            var result = await employeeService.UpdateEmployeeAsync(model);

            if (!result.Success)
            {
                ModelState.AddModelError(result.Field ?? string.Empty, result.Message);
                await FillDepartmentsAsync(model);
                return View("Form", model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Employees, PageAction.Delete)]
        public async Task<IActionResult> Delete(string id)
        {
            var result = await employeeService.DeleteEmployeeAsync(id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }

        private async Task FillDepartmentsAsync(EmployeeFormVm model)
        {
            var form = await employeeService.GetEmployeeFormAsync(null);
            model.Departments = form.Form?.Departments ?? [];
        }
        private async Task ApplyFormValidationAsync(EmployeeFormVm model)
        {
            model.FullName = EmployeeInput.NormalizeName(model.FullName);
            model.Nationality = EmployeeInput.NormalizeName(model.Nationality);
            model.PhoneNumber = EmployeeInput.NormalizeDigits(model.PhoneNumber);
            model.NationId = EmployeeInput.NormalizeDigits(model.NationId);

            var validation = await _employeeFormValidator.ValidateAsync(model);

            foreach (var error in validation.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }
    }
}
