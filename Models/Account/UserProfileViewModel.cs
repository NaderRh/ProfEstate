using System.ComponentModel.DataAnnotations;

namespace ProfEstate.Models.Account
{
    public class UserProfileViewModel
    {
        public string Email { get; set; } // للعرض فقط (لا يعدل)

        [Required(ErrorMessage = "الاسم مطلوب")]
        [Display(Name = "الاسم بالكامل")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        [Phone]
        [Display(Name = "رقم الهاتف")]
        public string PhoneNumber { get; set; }
    }
}
