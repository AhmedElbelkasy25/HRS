using HRS.Application.IRepositories;
using HRS.Application.IServices;
using HRS.Domain.Constants;
using HRS.Domain.Enums;
using HRS.Domain.Models;
using Microsoft.AspNetCore.Identity;

namespace HRS.Application.Services
{
    public class PermissionService(
        IUnitOfWork unitOfWork,
        UserManager<ApplicationUser> userManager) : IPermissionService
    {
        public async Task<bool> CanAsync(string? userName, string page, PageAction action)
        {
            if (string.IsNullOrEmpty(userName))
            {
                return false;
            }

            var user = await unitOfWork.ApplicationUsers.GetOneAsync(
                expression: u => u.UserName == userName,
                tracked: false);

            if (user is null)
            {
                return false;
            }

            if (await userManager.IsInRoleAsync(user, Roles.Hr))
            {
                return true;
            }

            if (user.GroupRuleId is null)
            {
                return false;
            }

            var rule = await unitOfWork.GroupPageRules.GetOneAsync(
                expression: r => r.GroupRuleId == user.GroupRuleId && r.Page.Name == page,
                tracked: false);

            if (rule is null)
            {
                return false;
            }

            return action switch
            {
                PageAction.View => rule.CanView,
                PageAction.Add => rule.CanAdd,
                PageAction.Edit => rule.CanEdit,
                _ => rule.CanDelete
            };
        }
    }
}
