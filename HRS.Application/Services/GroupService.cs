using HRS.Application.IRepositories;
using HRS.Application.Paging;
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
        public async Task<(bool Success, string Message, PagedResultVm<GroupListVm> Groups)> GetGroupsAsync(int page, int pageSize)
        {
            try
            {
                // The two counters are correlated subqueries, so a page of ten groups costs
                // one count query plus one page query and never loads the users table.
                var users = unitOfWork.ApplicationUsers.GetQueryable(tracked: false);

                var groups = await unitOfWork.GroupRules
                    .GetQueryable(tracked: false)
                    .OrderBy(g => g.Name)
                    .ThenBy(g => g.Id)
                    .Select(g => new GroupListVm
                    {
                        Id = g.Id,
                        Name = g.Name,
                        UsersCount = users.Count(u => u.GroupRuleId == g.Id),
                        PagesCount = g.GroupPageRules.Count(r => r.CanView)
                    })
                    .ToPagedResultAsync(page, pageSize);

                return (true, string.Empty, groups);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Loading the groups failed");
                return (false, "حدث خطأ أثناء تحميل المجموعات", new PagedResultVm<GroupListVm> { Page = page, PageSize = pageSize });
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
                    return (false, "المجموعة غير موجودة", null);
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
                    return (false, "من فضلك ادخل اسم المجموعة", null);
                }

                if (model.Permissions.All(p => !p.CanView && !p.CanAdd && !p.CanEdit && !p.CanDelete))
                {
                    return (false, "من فضلك قم بتحديد صلاحيات المجموعة قبل الاضافة", null);
                }

                var duplicate = await unitOfWork.GroupRules.GetOneAsync(
                    expression: g => g.Name == model.Name && g.Id != model.Id,
                    tracked: false);

                if (duplicate is not null)
                {
                    return (false, "اسم المجموعة مستخدم بالفعل", null);
                }

                GroupRule group;

                if (model.Id > 0)
                {
                    var existing = await unitOfWork.GroupRules.GetOneAsync(expression: g => g.Id == model.Id);

                    if (existing is null)
                    {
                        return (false, "المجموعة غير موجودة", null);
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

                return (true, "تم حفظ المجموعة بنجاح", group.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Saving the group {GroupName} failed", model.Name);
                return (false, "حدث خطأ أثناء حفظ المجموعة", null);
            }
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            try
            {
                var group = await unitOfWork.GroupRules.GetOneAsync(expression: g => g.Id == id);

                if (group is null)
                {
                    return (false, "المجموعة غير موجودة");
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

                return (true, "تم حذف المجموعة بنجاح");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Deleting the group {GroupId} failed", id);
                return (false, "حدث خطأ أثناء حذف المجموعة");
            }
        }
    }
}
