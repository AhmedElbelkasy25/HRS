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
        [Required(ErrorMessage = "من فضلك ادخل كلمة مرور صالحة")]
        [MinLength(8, ErrorMessage = "الباسورد 8 حروف على الأقل")]
        [DataType(DataType.Password)]
        [Display(Name = "كلمة المرور")]
        public string Password { get; set; } = string.Empty;
    }
}
