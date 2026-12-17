using HRS.Application.ViewModels;
using HRS.Domain.Models;

namespace HRS.Application.IServices
{
    public interface IAccountService
    {
        Task<(bool Success, IReadOnlyList<string> Messages, ApplicationUser? User)> LoginAsync(LoginVM model, string address);
        Task LogoutAsync();
        Task<(bool Success, string Message, PagedResultVm<UserListVm> Users)> GetUsersAsync(int page, int pageSize);
        Task<(bool Success, string Message, UserFormVm? Form)> GetUserFormAsync(string id);
        Task<(bool Success, string Message, string? Id)> CreateUserAsync(UserFormVm model);
        Task<(bool Success, string Message)> UpdateUserAsync(UserFormVm model);
        Task<(bool Success, string Message)> DeleteUserAsync(string id);
    }
}
