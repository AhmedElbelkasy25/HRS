using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace HRS.Application.ViewModels
{
    public class LoginVM
    {
        [Required(ErrorMessage = "من فضلك ادخل اسم مستخدم صالح")]
        [Display(Name = "البريد الإلكتروني أو اسم المستخدم")]
        public string EmailOrUserName { get; set; } = string.Empty;
        // No length rule here on purpose: the password policy lives in Identity
        // (Program.cs, Password.RequiredLength), and a second rule on the login form
        // would reject passwords the account system itself accepted.
        [Required(ErrorMessage = "من فضلك ادخل كلمة مرور صالحة")]
        [DataType(DataType.Password)]
        [Display(Name = "كلمة المرور")]
        public string Password { get; set; } = string.Empty;
    }
}
