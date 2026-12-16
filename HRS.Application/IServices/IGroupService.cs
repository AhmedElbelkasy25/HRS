using HRS.Application.ViewModels;

namespace HRS.Application.IServices
{
    public interface IGroupService
    {
        Task<(bool Success, string Message, List<GroupListVm> Groups)> GetGroupsAsync();
        Task<(bool Success, string Message, GroupFormVm? Form)> GetGroupFormAsync(int? id);
        Task<(bool Success, string Message, int? Id)> SaveAsync(GroupFormVm model);
        Task<(bool Success, string Message)> DeleteAsync(int id);
    }
}
