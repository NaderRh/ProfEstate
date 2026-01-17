using System.ComponentModel.DataAnnotations;

namespace ProfEstate.Models.OwnerModels
{
    public class OwnerMaintenanceDetailsViewModel
    {
        public int Id { get; set; }

        [Display(Name = "عنوان الطلب")]
        public string Title { get; set; }

        [Display(Name = "وصف المشكلة")]
        public string Description { get; set; }

        [Display(Name = "صورة المشكلة")]
        public string ImageUrl { get; set; }

        [Display(Name = "تاريخ الطلب")]
        public DateTime RequestDate { get; set; }

        [Display(Name = "الحالة")]
        public string Status { get; set; }

        [Display(Name = "الأولوية")]
        public string Priority { get; set; }

        // بيانات العقار
        [Display(Name = "اسم العقار")]
        public string PropertyName { get; set; }

        [Display(Name = "رقم الوحدة")]
        public string UnitNumber { get; set; }

        // بيانات المستأجر
        [Display(Name = "اسم المستأجر")]
        public string TenantName { get; set; }

        [Display(Name = "هاتف المستأجر")]
        public string TenantPhone { get; set; }
    }
}
