using HRS.Application.Adjustments;
using HRS.Application.IRepositories;
using HRS.Application.IServices;
using HRS.Application.Paging;
using HRS.Application.ViewModels;
using HRS.Domain.Constants;
using HRS.Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq.Expressions;

namespace HRS.Application.Services
{
    public class EmployeeService(
        UserManager<ApplicationUser> userManager,
        IUnitOfWork unitOfWork,
        ILogger<EmployeeService> logger) : IEmployeeService
    {
        public async Task<(bool Success, string Message, PagedResultVm<EmployeeListVm> Employees)> GetEmployeesAsync(string? search, int page, int pageSize)
        {
            try
            {
                var employees = await ApplySearch(ListQuery(), search)
                    .OrderBy(e => e.FullName)
                    .ThenBy(e => e.Id)
                    .Select(ToListVm())
                    .ToPagedResultAsync(page, pageSize);

                return (true, string.Empty, employees);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Loading the employees failed");
                return (false, "حدث خطأ أثناء تحميل الموظفين", new PagedResultVm<EmployeeListVm> { Page = page, PageSize = pageSize });
            }
        }

        public async Task<(bool Success, string Message, List<EmployeeListVm> Employees)> LookupEmployeesAsync(string? term, int limit)
        {
            try
            {
                var employees = await ApplySearch(ListQuery(), term)
                    .OrderBy(e => e.FullName)
                    .ThenBy(e => e.Id)
                    .Take(limit > 0 ? limit : 20)
                    .Select(ToListVm())
                    .ToListAsync();

                return (true, string.Empty, employees);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Loading the employee picker failed");
                return (false, "حدث خطأ أثناء تحميل الموظفين", []);
            }
        }

        public async Task<(bool Success, string Message, EmployeeFormVm? Form)> GetEmployeeFormAsync(string? id)
        {
            var departments = await GetDepartmentOptionsAsync();
            var form = new EmployeeFormVm { Departments = departments };

            if (string.IsNullOrEmpty(id))
            {
                return (true, string.Empty, form);
            }

            var employee = await unitOfWork.Employees
                .GetQueryable(tracked: false)
                .Include(e => e.WorkInfo)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee is null)
            {
                return (false, "الموظف غير موجود", null);
            }

            form.Id = employee.Id;
            form.FullName = employee.FullName ?? string.Empty;
            form.UserName = employee.UserName ?? string.Empty;
            form.Email = employee.Email ?? string.Empty;
            form.PhoneNumber = employee.PhoneNumber ?? string.Empty;
            form.Address = employee.Address;
            form.BirthDate = employee.BirthDate;
            form.Gender = employee.Gender;
            form.Nationality = employee.Nationality;
            form.NationId = employee.NationId;
            form.DepartmentId = employee.DepartmentId;
            form.HiringDate = employee.WorkInfo?.HiringDate;
            form.Salary = employee.WorkInfo?.Salary;
            form.ArrivalTime = employee.WorkInfo?.ArrivalTime;
            form.DepartureTime = employee.WorkInfo?.DepartureTime;

            return (true, string.Empty, form);
        }

        public async Task<(bool Success, string Message, string? Id, string? Field)> CreateEmployeeAsync(EmployeeFormVm model)
        {
            try
            {
                var validation = Validate(model);

                if (validation is not null)
                {
                    return (false, validation, null, null);
                }

                if (string.IsNullOrWhiteSpace(model.Password))
                {
                    return (false, "من فضلك ادخل كلمة المرور", null, null);
                }

                if (await userManager.FindByNameAsync(model.UserName) is not null)
                {
                    return (false, "اسم المستخدم مستخدم بالفعل", null, nameof(EmployeeFormVm.UserName));
                }

                if (await userManager.FindByEmailAsync(model.Email) is not null)
                {
                    return (false, "البريد الإلكتروني مستخدم بالفعل", null, nameof(EmployeeFormVm.Email));
                }

                var fullName = EmployeeInput.NormalizeName(model.FullName);

                var employee = new Employee
                {
                    UserName = model.UserName.Trim(),
                    Email = model.Email.Trim(),
                    FullName = fullName,
                    EmployeeNameKey = string.IsNullOrEmpty(fullName) ? null : fullName,
                    PhoneNumber = EmployeeInput.NormalizeDigits(model.PhoneNumber),
                    Address = model.Address,
                    BirthDate = model.BirthDate!.Value.Date,
                    Gender = model.Gender!.Value,
                    Nationality = model.Nationality.Trim(),
                    NationId = EmployeeInput.NormalizeDigits(model.NationId),
                    DepartmentId = model.DepartmentId!.Value,
                    UserType = "Employee",
                    EmailConfirmed = true,
                    WorkInfo = new WorkInfo
                    {
                        HiringDate = model.HiringDate!.Value.Date,
                        ArrivalTime = model.ArrivalTime!.Value,
                        DepartureTime = model.DepartureTime!.Value,
                        Salary = model.Salary!.Value
                    }
                };

                var result = await userManager.CreateAsync(employee, model.Password);

                if (!result.Succeeded)
                {
                    return (false, string.Join(", ", result.Errors.Select(e => e.Description)), null, null);
                }

                await userManager.AddToRoleAsync(employee, Roles.User);

                return (true, "تم إضافة الموظف بنجاح", employee.Id, null);
            }
            catch (Exception ex) when (EmployeeNameRules.IsDuplicateNameViolation(ex))
            {
                logger.LogWarning(ex, "Creating the employee {UserName} hit the employee name index", model.UserName);
                return (false, EmployeeNameRules.DuplicateMessage, null, nameof(EmployeeFormVm.FullName));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Creating the employee {UserName} failed", model.UserName);
                return (false, "حدث خطأ أثناء حفظ الموظف", null, null);
            }
        }

        public async Task<(bool Success, string Message, string? Field)> UpdateEmployeeAsync(EmployeeFormVm model)
        {
            try
            {
                var validation = Validate(model);

                if (validation is not null)
                {
                    return (false, validation, null);
                }

                if (string.IsNullOrEmpty(model.Id))
                {
                    return (false, "الموظف غير موجود", null);
                }

                var employee = await unitOfWork.Employees
                    .GetQueryable()
                    .Include(e => e.WorkInfo)
                    .FirstOrDefaultAsync(e => e.Id == model.Id);

                if (employee is null)
                {
                    return (false, "الموظف غير موجود", null);
                }

                var sameName = await userManager.FindByNameAsync(model.UserName);

                if (sameName is not null && sameName.Id != employee.Id)
                {
                    return (false, "اسم المستخدم مستخدم بالفعل", nameof(EmployeeFormVm.UserName));
                }

                var sameEmail = await userManager.FindByEmailAsync(model.Email);

                if (sameEmail is not null && sameEmail.Id != employee.Id)
                {
                    return (false, "البريد الإلكتروني مستخدم بالفعل", nameof(EmployeeFormVm.Email));
                }

                var fullName = EmployeeInput.NormalizeName(model.FullName);

                employee.FullName = fullName;
                employee.EmployeeNameKey = string.IsNullOrEmpty(fullName) ? null : fullName;
                employee.PhoneNumber = EmployeeInput.NormalizeDigits(model.PhoneNumber);
                employee.Address = model.Address;
                employee.BirthDate = model.BirthDate!.Value.Date;
                employee.Gender = model.Gender!.Value;
                employee.Nationality = model.Nationality.Trim();
                employee.NationId = EmployeeInput.NormalizeDigits(model.NationId);
                employee.DepartmentId = model.DepartmentId!.Value;
                employee.WorkInfo.HiringDate = model.HiringDate!.Value.Date;
                employee.WorkInfo.ArrivalTime = model.ArrivalTime!.Value;
                employee.WorkInfo.DepartureTime = model.DepartureTime!.Value;
                employee.WorkInfo.Salary = model.Salary!.Value;

                var nameResult = await userManager.SetUserNameAsync(employee, model.UserName.Trim());

                if (!nameResult.Succeeded)
                {
                    return (false, string.Join(", ", nameResult.Errors.Select(e => e.Description)), nameof(EmployeeFormVm.UserName));
                }

                var emailResult = await userManager.SetEmailAsync(employee, model.Email.Trim());

                if (!emailResult.Succeeded)
                {
                    return (false, string.Join(", ", emailResult.Errors.Select(e => e.Description)), nameof(EmployeeFormVm.Email));
                }

                var result = await userManager.UpdateAsync(employee);

                if (!result.Succeeded)
                {
                    return (false, string.Join(", ", result.Errors.Select(e => e.Description)), null);
                }

                if (!string.IsNullOrWhiteSpace(model.Password))
                {
                    var token = await userManager.GeneratePasswordResetTokenAsync(employee);
                    var passwordResult = await userManager.ResetPasswordAsync(employee, token, model.Password);

                    if (!passwordResult.Succeeded)
                    {
                        return (false, string.Join(", ", passwordResult.Errors.Select(e => e.Description)), nameof(EmployeeFormVm.Password));
                    }
                }

                return (true, "تم تعديل بيانات الموظف بنجاح", null);
            }
            catch (Exception ex) when (EmployeeNameRules.IsDuplicateNameViolation(ex))
            {
                logger.LogWarning(ex, "Updating the employee {EmployeeId} hit the employee name index", model.Id);
                return (false, EmployeeNameRules.DuplicateMessage, nameof(EmployeeFormVm.FullName));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Updating the employee {EmployeeId} failed", model.Id);
                return (false, "حدث خطأ أثناء حفظ الموظف", null);
            }
        }

        public async Task<(bool Success, string Message)> DeleteEmployeeAsync(string id)
        {
            try
            {
                var employee = await userManager.FindByIdAsync(id);

                if (employee is null)
                {
                    return (false, "الموظف غير موجود");
                }

                var result = await userManager.DeleteAsync(employee);

                if (!result.Succeeded)
                {
                    return (false, string.Join(", ", result.Errors.Select(e => e.Description)));
                }

                return (true, "تم حذف الموظف بنجاح");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Deleting the employee {EmployeeId} failed", id);
                return (false, "حدث خطأ أثناء حذف الموظف");
            }
        }

        private IQueryable<Employee> ListQuery()
        {
            return unitOfWork.Employees.GetQueryable(tracked: false);
        }

        private static IQueryable<Employee> ApplySearch(IQueryable<Employee> query, string? search)
        {
            if (string.IsNullOrWhiteSpace(search))
            {
                return query;
            }

            return query.Where(e =>
                (e.FullName != null && e.FullName.Contains(search)) ||
                (e.UserName != null && e.UserName.Contains(search)) ||
                e.NationId.Contains(search));
        }


        private static Expression<Func<Employee, EmployeeListVm>> ToListVm()
        {
            return e => new EmployeeListVm
            {
                Id = e.Id,
                FullName = e.FullName ?? string.Empty,
                UserName = e.UserName ?? string.Empty,
                Email = e.Email ?? string.Empty,
                PhoneNumber = e.PhoneNumber ?? string.Empty,
                Department = e.Department != null ? e.Department.Name : string.Empty,
                Nationality = e.Nationality,
                HiringDate = e.WorkInfo != null ? e.WorkInfo.HiringDate : DateTime.MinValue,
                Salary = e.WorkInfo != null ? e.WorkInfo.Salary : 0
            };
        }

        private async Task<List<OptionVm>> GetDepartmentOptionsAsync()
        {
            var departments = await unitOfWork.Departments.GetAsync(tracked: false, orderBy: d => d.OrderBy(x => x.Name));

            return departments.Select(d => new OptionVm { Id = d.Id, Name = d.Name }).ToList();
        }

        private static string? Validate(EmployeeFormVm model)
        {
            if (string.IsNullOrWhiteSpace(model.FullName))
            {
                return "هذا الحقل مطلوب";
            }

            if (string.IsNullOrWhiteSpace(model.PhoneNumber) || model.PhoneNumber.Length != 11 || !model.PhoneNumber.All(char.IsDigit))
            {
                return "من فضلك ادخل رقم تليفون صحيح";
            }

            if (model.BirthDate is null)
            {
                return "من فضلك ادخل تاريخ الميلاد الصحيح";
            }

            if (model.BirthDate.Value.Date > DateTime.Today.AddYears(-20))
            {
                return "يجب الا يقل عمر الموظف عن 20 سنة";
            }

            if (string.IsNullOrWhiteSpace(model.NationId) || model.NationId.Length < 14 || !model.NationId.All(char.IsDigit))
            {
                return "يجب الا يقل الرقم القومى عن 14 رقم !";
            }

            if (model.HiringDate is null || model.HiringDate.Value.Date.Year < 2008)
            {
                return "من فضلك ادخل تاريخ تعاقد صحيح";
            }

            if (model.Salary is null || model.Salary <= 0)
            {
                return "من فضلك ادخل راتب صحيح";
            }

            if (model.ArrivalTime is null || model.DepartureTime is null)
            {
                return "هذا الحقل مطلوب";
            }

            if (model.ArrivalTime.Value >= model.DepartureTime.Value)
            {
                return "هذا الحقل مطلوب";
            }

            if (model.DepartmentId is null)
            {
                return "هذا الحقل مطلوب";
            }

            if (model.Gender is null)
            {
                return "هذا الحقل مطلوب";
            }

            if (string.IsNullOrWhiteSpace(model.Nationality))
            {
                return "هذا الحقل مطلوب";
            }

            return null;
        }
    }
}
