using HRS.Domain.Enums;

namespace HRS.Application.IServices
{
    public interface IPermissionService
    {
        Task<bool> CanAsync(string? userName, string page, PageAction action);
    }
}
