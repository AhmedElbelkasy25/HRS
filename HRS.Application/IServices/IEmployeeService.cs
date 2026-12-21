using HRS.Application.ViewModels;

namespace HRS.Application.IServices
{
    public interface IEmployeeService
    {
        Task<(bool Success, string Message, PagedResultVm<EmployeeListVm> Employees)> GetEmployeesAsync(string? search, int page, int pageSize);
        Task<(bool Success, string Message, List<EmployeeListVm> Employees)> LookupEmployeesAsync(string? term, int limit);
        Task<(bool Success, string Message, EmployeeFormVm? Form)> GetEmployeeFormAsync(string? id);
        Task<(bool Success, string Message, string? Id, string? Field)> CreateEmployeeAsync(EmployeeFormVm model);
        Task<(bool Success, string Message, string? Field)> UpdateEmployeeAsync(EmployeeFormVm model);
        Task<(bool Success, string Message)> DeleteEmployeeAsync(string id);
    }
}
