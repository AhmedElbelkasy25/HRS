using HRS.Application.IRepositories;
using HRS.Domain.Constants;
using HRS.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HRS.Authorization
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class PermissionAttribute : Attribute, IAsyncAuthorizationFilter
    {
        private readonly string _page;
        private readonly PageAction _action;

        public PermissionAttribute(string page, PageAction action)
        {
            _page = page;
            _action = action;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;

            if (user.Identity?.IsAuthenticated != true)
            {
                context.Result = new ChallengeResult();
                return;
            }

            if (user.IsInRole(Roles.Hr))
            {
                return;
            }

            var unitOfWork = context.HttpContext.RequestServices.GetRequiredService<IUnitOfWork>();
            var userName = user.Identity.Name;

            var applicationUser = await unitOfWork.ApplicationUsers.GetOneAsync(
                expression: u => u.UserName == userName,
                tracked: false);

            if (applicationUser?.GroupRuleId is null)
            {
                context.Result = new ForbidResult();
                return;
            }

            var rule = await unitOfWork.GroupPageRules.GetOneAsync(
                expression: r => r.GroupRuleId == applicationUser.GroupRuleId && r.Page.Name == _page,
                tracked: false);

            var allowed = rule is not null && _action switch
            {
                PageAction.View => rule.CanView,
                PageAction.Add => rule.CanAdd,
                PageAction.Edit => rule.CanEdit,
                _ => rule.CanDelete
            };

            if (!allowed)
            {
                context.Result = new ForbidResult();
            }
        }
    }
}
