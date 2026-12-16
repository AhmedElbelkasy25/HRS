using HRS.Application.ViewModels;

namespace HRS.Application.IServices
{
    public interface IEmployeeService
    {
        Task<(bool Success, string Message, List<EmployeeListVm> Employees)> GetEmployeesAsync(string? search);
        Task<(bool Success, string Message, EmployeeFormVm? Form)> GetEmployeeFormAsync(string? id);
        Task<(bool Success, string Message, string? Id)> CreateEmployeeAsync(EmployeeFormVm model);
        Task<(bool Success, string Message)> UpdateEmployeeAsync(EmployeeFormVm model);
        Task<(bool Success, string Message)> DeleteEmployeeAsync(string id);
    }
}
