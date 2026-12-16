using HRS.Application.IRepositories;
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
        ILogger<AccountService> logger) : IAccountService
    {
        public async Task<(bool Success, string Message, ApplicationUser? User)> LoginAsync(LoginVM model)
        {
            try
            {
                var user = await userManager.FindByNameAsync(model.EmailOrUserName);

                if (user is null)
                {
                    user = await userManager.FindByEmailAsync(model.EmailOrUserName);
                }

                if (user is null)
                {
                    return (false, "Please enter a valid username", null);
                }

                var result = await signInManager.PasswordSignInAsync(user, model.Password, false, false);

                if (result.Succeeded)
                {
                    return (true, "Logged in successfully", user);
                }

                if (result.IsLockedOut)
                {
                    return (false, "This account is locked, please try again later", null);
                }

                return (false, "Please enter a valid password", null);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Login failed for {UserName}", model.EmailOrUserName);
                return (false, "Something went wrong, please try again", null);
            }
        }

        public async Task LogoutAsync()
        {
            await signInManager.SignOutAsync();
        }

        public async Task<(bool Success, string Message, List<UserListVm> Users)> GetUsersAsync()
        {
            try
            {
                var users = await unitOfWork.ApplicationUsers
                    .GetQueryable(tracked: false)
                    .Include(u => u.GroupRule)
                    .ToListAsync();

                var result = users
                    .Where(u => u is not Employee)
                    .Select(u => new UserListVm
                    {
                        Id = u.Id,
                        FullName = u.FullName ?? string.Empty,
                        UserName = u.UserName ?? string.Empty,
                        Email = u.Email ?? string.Empty,
                        PhoneNumber = u.PhoneNumber ?? string.Empty,
                        GroupName = u.GroupRule?.Name ?? "No group",
                        UserType = string.IsNullOrWhiteSpace(u.UserType) ? Roles.User : u.UserType
                    })
                    .OrderBy(u => u.FullName)
                    .ToList();

                return (true, string.Empty, result);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Loading the users failed");
                return (false, "Something went wrong while loading the users", []);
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
                return (false, "User not found", null);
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
                    return (false, "Please enter a password", null);
                }

                if (await userManager.FindByNameAsync(model.UserName) is not null)
                {
                    return (false, "This username is already used", null);
                }

                if (await userManager.FindByEmailAsync(model.Email) is not null)
                {
                    return (false, "This email is already used", null);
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

                return (true, "User added successfully", user.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Creating the user {UserName} failed", model.UserName);
                return (false, "Something went wrong while saving the user", null);
            }
        }

        public async Task<(bool Success, string Message)> UpdateUserAsync(UserFormVm model)
        {
            try
            {
                if (string.IsNullOrEmpty(model.Id))
                {
                    return (false, "User not found");
                }

                var user = await userManager.FindByIdAsync(model.Id);

                if (user is null)
                {
                    return (false, "User not found");
                }

                var sameName = await userManager.FindByNameAsync(model.UserName);

                if (sameName is not null && sameName.Id != user.Id)
                {
                    return (false, "This username is already used");
                }

                var sameEmail = await userManager.FindByEmailAsync(model.Email);

                if (sameEmail is not null && sameEmail.Id != user.Id)
                {
                    return (false, "This email is already used");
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

                return (true, "User updated successfully");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Updating the user {UserId} failed", model.Id);
                return (false, "Something went wrong while saving the user");
            }
        }

        public async Task<(bool Success, string Message)> DeleteUserAsync(string id)
        {
            try
            {
                var user = await userManager.FindByIdAsync(id);

                if (user is null)
                {
                    return (false, "User not found");
                }

                if (await userManager.IsInRoleAsync(user, Roles.Hr))
                {
                    return (false, "The HR account cannot be deleted");
                }

                var result = await userManager.DeleteAsync(user);

                if (!result.Succeeded)
                {
                    return (false, string.Join(", ", result.Errors.Select(e => e.Description)));
                }

                return (true, "User deleted successfully");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Deleting the user {UserId} failed", id);
                return (false, "Something went wrong while deleting the user");
            }
        }

        private async Task<List<OptionVm>> GetGroupOptionsAsync()
        {
            var groups = await unitOfWork.GroupRules.GetAsync(tracked: false, orderBy: g => g.OrderBy(x => x.Name));

            return groups.Select(g => new OptionVm { Id = g.Id, Name = g.Name }).ToList();
        }
    }
}
