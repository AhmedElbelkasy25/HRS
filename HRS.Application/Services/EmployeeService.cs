using HRS.Application.IRepositories;
using HRS.Application.IServices;
using HRS.Application.ViewModels;
using HRS.Domain.Constants;
using HRS.Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HRS.Application.Services
{
    public class EmployeeService(
        UserManager<ApplicationUser> userManager,
        IUnitOfWork unitOfWork,
        ILogger<EmployeeService> logger) : IEmployeeService
    {
        public async Task<(bool Success, string Message, List<EmployeeListVm> Employees)> GetEmployeesAsync(string? search)
        {
            try
            {
                var query = unitOfWork.Employees
                    .GetQueryable(tracked: false)
                    .Include(e => e.Department)
                    .Include(e => e.WorkInfo)
                    .AsQueryable();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    query = query.Where(e =>
                        (e.FullName != null && e.FullName.Contains(search)) ||
                        (e.UserName != null && e.UserName.Contains(search)) ||
                        e.NationId.Contains(search));
                }

                var employees = await query
                    .OrderBy(e => e.FullName)
                    .ToListAsync();

                var result = employees
                    .Select(e => new EmployeeListVm
                    {
                        Id = e.Id,
                        FullName = e.FullName ?? string.Empty,
                        UserName = e.UserName ?? string.Empty,
                        Email = e.Email ?? string.Empty,
                        PhoneNumber = e.PhoneNumber ?? string.Empty,
                        Department = e.Department?.Name ?? string.Empty,
                        Nationality = e.Nationality,
                        HiringDate = e.WorkInfo?.HiringDate ?? DateTime.MinValue,
                        Salary = e.WorkInfo?.Salary ?? 0
                    })
                    .ToList();

                return (true, string.Empty, result);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Loading the employees failed");
                return (false, "Something went wrong while loading the employees", []);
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
                return (false, "Employee not found", null);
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

        public async Task<(bool Success, string Message, string? Id)> CreateEmployeeAsync(EmployeeFormVm model)
        {
            try
            {
                var validation = Validate(model);

                if (validation is not null)
                {
                    return (false, validation, null);
                }

                if (string.IsNullOrWhiteSpace(model.Password))
                {
                    return (false, "Please enter a password", null);
                }

                if (await userManager.FindByNameAsync(model.UserName) is not null)
                {
                    return (false, "This username is already used", null);
                }

                if (await userManager.FindByEmailAsync(model.Email) is not null)
                {
                    return (false, "This email is already used", null);
                }

                var employee = new Employee
                {
                    UserName = model.UserName.Trim(),
                    Email = model.Email.Trim(),
                    FullName = model.FullName.Trim(),
                    PhoneNumber = model.PhoneNumber,
                    Address = model.Address,
                    BirthDate = model.BirthDate!.Value.Date,
                    Gender = model.Gender!.Value,
                    Nationality = model.Nationality.Trim(),
                    NationId = model.NationId.Trim(),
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
                    return (false, string.Join(", ", result.Errors.Select(e => e.Description)), null);
                }

                await userManager.AddToRoleAsync(employee, Roles.User);

                return (true, "Employee added successfully", employee.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Creating the employee {UserName} failed", model.UserName);
                return (false, "Something went wrong while saving the employee", null);
            }
        }

        public async Task<(bool Success, string Message)> UpdateEmployeeAsync(EmployeeFormVm model)
        {
            try
            {
                var validation = Validate(model);

                if (validation is not null)
                {
                    return (false, validation);
                }

                if (string.IsNullOrEmpty(model.Id))
                {
                    return (false, "Employee not found");
                }

                var employee = await unitOfWork.Employees
                    .GetQueryable()
                    .Include(e => e.WorkInfo)
                    .FirstOrDefaultAsync(e => e.Id == model.Id);

                if (employee is null)
                {
                    return (false, "Employee not found");
                }

                var sameName = await userManager.FindByNameAsync(model.UserName);

                if (sameName is not null && sameName.Id != employee.Id)
                {
                    return (false, "This username is already used");
                }

                var sameEmail = await userManager.FindByEmailAsync(model.Email);

                if (sameEmail is not null && sameEmail.Id != employee.Id)
                {
                    return (false, "This email is already used");
                }

                employee.FullName = model.FullName.Trim();
                employee.PhoneNumber = model.PhoneNumber;
                employee.Address = model.Address;
                employee.BirthDate = model.BirthDate!.Value.Date;
                employee.Gender = model.Gender!.Value;
                employee.Nationality = model.Nationality.Trim();
                employee.NationId = model.NationId.Trim();
                employee.DepartmentId = model.DepartmentId!.Value;
                employee.WorkInfo.HiringDate = model.HiringDate!.Value.Date;
                employee.WorkInfo.ArrivalTime = model.ArrivalTime!.Value;
                employee.WorkInfo.DepartureTime = model.DepartureTime!.Value;
                employee.WorkInfo.Salary = model.Salary!.Value;

                var nameResult = await userManager.SetUserNameAsync(employee, model.UserName.Trim());

                if (!nameResult.Succeeded)
                {
                    return (false, string.Join(", ", nameResult.Errors.Select(e => e.Description)));
                }

                var emailResult = await userManager.SetEmailAsync(employee, model.Email.Trim());

                if (!emailResult.Succeeded)
                {
                    return (false, string.Join(", ", emailResult.Errors.Select(e => e.Description)));
                }

                var result = await userManager.UpdateAsync(employee);

                if (!result.Succeeded)
                {
                    return (false, string.Join(", ", result.Errors.Select(e => e.Description)));
                }

                if (!string.IsNullOrWhiteSpace(model.Password))
                {
                    var token = await userManager.GeneratePasswordResetTokenAsync(employee);
                    var passwordResult = await userManager.ResetPasswordAsync(employee, token, model.Password);

                    if (!passwordResult.Succeeded)
                    {
                        return (false, string.Join(", ", passwordResult.Errors.Select(e => e.Description)));
                    }
                }

                return (true, "Employee updated successfully");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Updating the employee {EmployeeId} failed", model.Id);
                return (false, "Something went wrong while saving the employee");
            }
        }

        public async Task<(bool Success, string Message)> DeleteEmployeeAsync(string id)
        {
            try
            {
                var employee = await userManager.FindByIdAsync(id);

                if (employee is null)
                {
                    return (false, "Employee not found");
                }

                var result = await userManager.DeleteAsync(employee);

                if (!result.Succeeded)
                {
                    return (false, string.Join(", ", result.Errors.Select(e => e.Description)));
                }

                return (true, "Employee deleted successfully");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Deleting the employee {EmployeeId} failed", id);
                return (false, "Something went wrong while deleting the employee");
            }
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
                return "Please enter the full name";
            }

            if (string.IsNullOrWhiteSpace(model.PhoneNumber) || model.PhoneNumber.Length != 11 || !model.PhoneNumber.All(char.IsDigit))
            {
                return "Please enter a valid phone number";
            }

            if (model.BirthDate is null)
            {
                return "Please enter a valid birth date";
            }

            if (model.BirthDate.Value.Date > DateTime.Today.AddYears(-20))
            {
                return "The employee age must be at least 20 years";
            }

            if (string.IsNullOrWhiteSpace(model.NationId) || model.NationId.Length < 14 || !model.NationId.All(char.IsDigit))
            {
                return "The national id must be at least 14 digits";
            }

            if (model.HiringDate is null || model.HiringDate.Value.Date.Year < 2008)
            {
                return "Please enter a valid hiring date";
            }

            if (model.Salary is null || model.Salary <= 0)
            {
                return "Please enter a valid salary";
            }

            if (model.ArrivalTime is null || model.DepartureTime is null)
            {
                return "Please enter the arrival and departure time";
            }

            if (model.ArrivalTime.Value >= model.DepartureTime.Value)
            {
                return "The departure time must be after the arrival time";
            }

            if (model.DepartmentId is null)
            {
                return "Please select the department";
            }

            if (model.Gender is null)
            {
                return "Please select the gender";
            }

            if (string.IsNullOrWhiteSpace(model.Nationality))
            {
                return "Please enter the nationality";
            }

            return null;
        }
    }
}
