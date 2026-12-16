using HRS.Application.IRepositories;
using HRS.Application.IServices;
using HRS.Application.ViewModels;
using HRS.Domain.Constants;
using HRS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HRS.Application.Services
{
    public class GroupService(
        IUnitOfWork unitOfWork,
        ILogger<GroupService> logger) : IGroupService
    {
        public async Task<(bool Success, string Message, List<GroupListVm> Groups)> GetGroupsAsync()
        {
            try
            {
                var groups = await unitOfWork.GroupRules
                    .GetQueryable(tracked: false)
                    .Include(g => g.GroupPageRules)
                    .OrderBy(g => g.Name)
                    .ToListAsync();

                var users = await unitOfWork.ApplicationUsers
                    .GetQueryable(tracked: false)
                    .Where(u => u.GroupRuleId != null)
                    .Select(u => u.GroupRuleId)
                    .ToListAsync();

                var result = groups
                    .Select(g => new GroupListVm
                    {
                        Id = g.Id,
                        Name = g.Name,
                        UsersCount = users.Count(u => u == g.Id),
                        PagesCount = g.GroupPageRules.Count(r => r.CanView)
                    })
                    .ToList();

                return (true, string.Empty, result);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Loading the groups failed");
                return (false, "Something went wrong while loading the groups", []);
            }
        }

        public async Task<(bool Success, string Message, GroupFormVm? Form)> GetGroupFormAsync(int? id)
        {
            var pages = await unitOfWork.Pages
                .GetQueryable(tracked: false)
                .OrderBy(p => p.Id)
                .ToListAsync();

            var form = new GroupFormVm();
            List<GroupPageRule> rules = [];

            if (id is not null)
            {
                var group = await unitOfWork.GroupRules.GetOneAsync(expression: g => g.Id == id, tracked: false);

                if (group is null)
                {
                    return (false, "Group not found", null);
                }

                form.Id = group.Id;
                form.Name = group.Name;
                rules = (await unitOfWork.GroupPageRules.GetAsync(expression: r => r.GroupRuleId == id, tracked: false)).ToList();
            }

            form.Permissions = pages
                .Select(p =>
                {
                    var rule = rules.FirstOrDefault(r => r.PageId == p.Id);

                    return new PagePermissionVm
                    {
                        PageId = p.Id,
                        PageName = Pages.DisplayName(p.Name),
                        CanView = rule?.CanView ?? false,
                        CanAdd = rule?.CanAdd ?? false,
                        CanEdit = rule?.CanEdit ?? false,
                        CanDelete = rule?.CanDelete ?? false
                    };
                })
                .ToList();

            return (true, string.Empty, form);
        }

        public async Task<(bool Success, string Message, int? Id)> SaveAsync(GroupFormVm model)
        {
            try
            {
                model.Name = model.Name.Trim();

                if (string.IsNullOrWhiteSpace(model.Name))
                {
                    return (false, "Please enter the group name", null);
                }

                if (model.Permissions.All(p => !p.CanView && !p.CanAdd && !p.CanEdit && !p.CanDelete))
                {
                    return (false, "Please select the group permissions before saving", null);
                }

                var duplicate = await unitOfWork.GroupRules.GetOneAsync(
                    expression: g => g.Name == model.Name && g.Id != model.Id,
                    tracked: false);

                if (duplicate is not null)
                {
                    return (false, "This group name is already used", null);
                }

                GroupRule group;

                if (model.Id > 0)
                {
                    var existing = await unitOfWork.GroupRules.GetOneAsync(expression: g => g.Id == model.Id);

                    if (existing is null)
                    {
                        return (false, "Group not found", null);
                    }

                    existing.Name = model.Name;
                    await unitOfWork.GroupRules.EditAsync(existing);
                    group = existing;
                }
                else
                {
                    group = new GroupRule { Name = model.Name };
                    await unitOfWork.GroupRules.CreateAsync(group);
                }

                var oldRules = (await unitOfWork.GroupPageRules.GetAsync(expression: r => r.GroupRuleId == group.Id)).ToList();

                if (oldRules.Count > 0)
                {
                    await unitOfWork.GroupPageRules.DeleteAllAsync(oldRules);
                }

                var newRules = model.Permissions
                    .Where(p => p.CanView || p.CanAdd || p.CanEdit || p.CanDelete)
                    .Select(p => new GroupPageRule
                    {
                        GroupRuleId = group.Id,
                        PageId = p.PageId,
                        CanView = p.CanView,
                        CanAdd = p.CanAdd,
                        CanEdit = p.CanEdit,
                        CanDelete = p.CanDelete
                    })
                    .ToList();

                if (newRules.Count > 0)
                {
                    await unitOfWork.GroupPageRules.CreateAllAsync(newRules);
                }

                return (true, "Group saved successfully", group.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Saving the group {GroupName} failed", model.Name);
                return (false, "Something went wrong while saving the group", null);
            }
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            try
            {
                var group = await unitOfWork.GroupRules.GetOneAsync(expression: g => g.Id == id);

                if (group is null)
                {
                    return (false, "Group not found");
                }

                var users = (await unitOfWork.ApplicationUsers.GetAsync(expression: u => u.GroupRuleId == id)).ToList();

                foreach (var user in users)
                {
                    user.GroupRuleId = null;
                }

                if (users.Count > 0)
                {
                    await unitOfWork.ApplicationUsers.EditAllAsync(users);
                }

                var rules = (await unitOfWork.GroupPageRules.GetAsync(expression: r => r.GroupRuleId == id)).ToList();

                if (rules.Count > 0)
                {
                    await unitOfWork.GroupPageRules.DeleteAllAsync(rules);
                }

                await unitOfWork.GroupRules.DeleteAsync(group);

                return (true, "Group deleted successfully");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Deleting the group {GroupId} failed", id);
                return (false, "Something went wrong while deleting the group");
            }
        }
    }
}
