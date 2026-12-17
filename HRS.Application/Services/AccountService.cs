using HRS.Application.IRepositories;
using HRS.Application.Paging;
using HRS.Application.IServices;
using HRS.Application.ViewModels;
using HRS.Domain.Constants;
using HRS.Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HRS.Application.Services
{
    public class AccountService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IUnitOfWork unitOfWork,
        IRateLimitService rateLimitService,
        ILogger<AccountService> logger) : IAccountService
    {
        private static readonly string[] InvalidCredentials =
        [
            "من فضلك ادخل اسم مستخدم صالح",
            "من فضلك ادخل كلمة مرور صالحة"
        ];

        public async Task<(bool Success, IReadOnlyList<string> Messages, ApplicationUser? User)> LoginAsync(LoginVM model, string address)
        {
            try
            {
                // The ban is checked before anything else, so a stopped pair is refused even
                // with the right password, and nothing about the account is looked up.
                if (rateLimitService.SignInBanRemaining(address, model.EmailOrUserName) is { } banned)
                {
                    return (false, [BannedMessage(banned)], null);
                }

                var user = await userManager.FindByNameAsync(model.EmailOrUserName);

                if (user is null)
                {
                    user = await userManager.FindByEmailAsync(model.EmailOrUserName);
                }

                // SRS 3.1.1 rule 2: a wrong user name, a wrong password, or both, show the
                // two sentences together. The two cases are not told apart on purpose.
                if (user is null)
                {
                    return (false, FailureMessages(address, model.EmailOrUserName), null);
                }

                var result = await signInManager.PasswordSignInAsync(user, model.Password, false, false);

                if (result.Succeeded)
                {
                    rateLimitService.RegisterSuccessfulSignIn(address, model.EmailOrUserName);
                    return (true, [], user);
                }

                if (result.IsLockedOut)
                {
                    return (false, ["الحساب مغلق، حاول مرة أخرى لاحقاً"], null);
                }

                return (false, FailureMessages(address, model.EmailOrUserName), null);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Login failed for {UserName}", model.EmailOrUserName);
                return (false, ["حدث خطأ، حاول مرة أخرى"], null);
            }
        }

        // A failed attempt is counted first. The attempt that fills the count reports the ban
        // instead of the two sentences, because that is the news the person needs.
        private IReadOnlyList<string> FailureMessages(string address, string userName)
        {
            return rateLimitService.RegisterFailedSignIn(address, userName) is { } banned
                ? [BannedMessage(banned)]
                : InvalidCredentials;
        }

        private static string BannedMessage(TimeSpan remaining)
        {
            var minutes = Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes));

            return minutes == 1
                ? "محاولات دخول خاطئة كثيرة، تم إيقاف تسجيل الدخول لمدة دقيقة واحدة. حاول مرة أخرى بعدها."
                : $"محاولات دخول خاطئة كثيرة، تم إيقاف تسجيل الدخول لمدة {minutes} دقائق. حاول مرة أخرى بعدها.";
        }

        public async Task LogoutAsync()
        {
            await signInManager.SignOutAsync();
        }

        public async Task<(bool Success, string Message, PagedResultVm<UserListVm> Users)> GetUsersAsync(int page, int pageSize)
        {
            try
            {
                var users = await unitOfWork.ApplicationUsers
                    .GetQueryable(tracked: false)
                    .Where(u => !(u is Employee))
                    .OrderBy(u => u.FullName)
                    .ThenBy(u => u.Id)
                    .Select(u => new UserListVm
                    {
                        Id = u.Id,
                        FullName = u.FullName ?? string.Empty,
                        UserName = u.UserName ?? string.Empty,
                        Email = u.Email ?? string.Empty,
                        PhoneNumber = u.PhoneNumber ?? string.Empty,
                        GroupName = u.GroupRule != null ? u.GroupRule.Name : "No group",
                        UserType = u.UserType == null || u.UserType == string.Empty ? Roles.User : u.UserType
                    })
                    .ToPagedResultAsync(page, pageSize);

                return (true, string.Empty, users);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Loading the users failed");
                return (false, "حدث خطأ أثناء تحميل المستخدمين", new PagedResultVm<UserListVm> { Page = page, PageSize = pageSize });
            }
        }

        public async Task<(bool Success, string Message, UserFormVm? Form)> GetUserFormAsync(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return (true, string.Empty, new UserFormVm { Groups = await GetGroupOptionsAsync() });
            }

            var user = await userManager.FindByIdAsync(id);

            if (user is null)
            {
                return (false, "المستخدم غير موجود", null);
            }

            var form = new UserFormVm
            {
                Id = user.Id,
                FullName = user.FullName ?? string.Empty,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                Address = user.Address,
                GroupRuleId = user.GroupRuleId,
                Groups = await GetGroupOptionsAsync()
            };

            return (true, string.Empty, form);
        }

        public async Task<(bool Success, string Message, string? Id)> CreateUserAsync(UserFormVm model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.Password))
                {
                    return (false, "من فضلك ادخل كلمة المرور", null);
                }

                if (await userManager.FindByNameAsync(model.UserName) is not null)
                {
                    return (false, "اسم المستخدم مستخدم بالفعل", null);
                }

                if (await userManager.FindByEmailAsync(model.Email) is not null)
                {
                    return (false, "البريد الإلكتروني مستخدم بالفعل", null);
                }

                var user = new ApplicationUser
                {
                    UserName = model.UserName.Trim(),
                    Email = model.Email.Trim(),
                    FullName = model.FullName.Trim(),
                    PhoneNumber = model.PhoneNumber,
                    Address = model.Address,
                    GroupRuleId = model.GroupRuleId,
                    UserType = Roles.User,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(user, model.Password);

                if (!result.Succeeded)
                {
                    return (false, string.Join(", ", result.Errors.Select(e => e.Description)), null);
                }

                await userManager.AddToRoleAsync(user, Roles.User);

                return (true, "تم إضافة المستخدم بنجاح", user.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Creating the user {UserName} failed", model.UserName);
                return (false, "حدث خطأ أثناء حفظ المستخدم", null);
            }
        }

        public async Task<(bool Success, string Message)> UpdateUserAsync(UserFormVm model)
        {
            try
            {
                if (string.IsNullOrEmpty(model.Id))
                {
                    return (false, "المستخدم غير موجود");
                }

                var user = await userManager.FindByIdAsync(model.Id);

                if (user is null)
                {
                    return (false, "المستخدم غير موجود");
                }

                var sameName = await userManager.FindByNameAsync(model.UserName);

                if (sameName is not null && sameName.Id != user.Id)
                {
                    return (false, "اسم المستخدم مستخدم بالفعل");
                }

                var sameEmail = await userManager.FindByEmailAsync(model.Email);

                if (sameEmail is not null && sameEmail.Id != user.Id)
                {
                    return (false, "البريد الإلكتروني مستخدم بالفعل");
                }

                user.FullName = model.FullName.Trim();
                user.PhoneNumber = model.PhoneNumber;
                user.Address = model.Address;
                user.GroupRuleId = model.GroupRuleId;

                var nameResult = await userManager.SetUserNameAsync(user, model.UserName.Trim());

                if (!nameResult.Succeeded)
                {
                    return (false, string.Join(", ", nameResult.Errors.Select(e => e.Description)));
                }

                var emailResult = await userManager.SetEmailAsync(user, model.Email.Trim());

                if (!emailResult.Succeeded)
                {
                    return (false, string.Join(", ", emailResult.Errors.Select(e => e.Description)));
                }

                var result = await userManager.UpdateAsync(user);

                if (!result.Succeeded)
                {
                    return (false, string.Join(", ", result.Errors.Select(e => e.Description)));
                }

                if (!string.IsNullOrWhiteSpace(model.Password))
                {
                    var token = await userManager.GeneratePasswordResetTokenAsync(user);
                    var passwordResult = await userManager.ResetPasswordAsync(user, token, model.Password);

                    if (!passwordResult.Succeeded)
                    {
                        return (false, string.Join(", ", passwordResult.Errors.Select(e => e.Description)));
                    }
                }

                return (true, "تم تعديل بيانات المستخدم بنجاح");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Updating the user {UserId} failed", model.Id);
                return (false, "حدث خطأ أثناء حفظ المستخدم");
            }
        }

        public async Task<(bool Success, string Message)> DeleteUserAsync(string id)
        {
            try
            {
                var user = await userManager.FindByIdAsync(id);

                if (user is null)
                {
                    return (false, "المستخدم غير موجود");
                }

                if (await userManager.IsInRoleAsync(user, Roles.Hr))
                {
                    return (false, "لا يمكن حذف حساب الموارد البشرية");
                }

                var result = await userManager.DeleteAsync(user);

                if (!result.Succeeded)
                {
                    return (false, string.Join(", ", result.Errors.Select(e => e.Description)));
                }

                return (true, "تم حذف المستخدم بنجاح");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Deleting the user {UserId} failed", id);
                return (false, "حدث خطأ أثناء حذف المستخدم");
            }
        }

        private async Task<List<OptionVm>> GetGroupOptionsAsync()
        {
            var groups = await unitOfWork.GroupRules.GetAsync(tracked: false, orderBy: g => g.OrderBy(x => x.Name));

            return groups.Select(g => new OptionVm { Id = g.Id, Name = g.Name }).ToList();
        }
    }
}
