namespace ProfEstate.Models.UnitViewModel
{
    public class UnitsViewModel
    {
        public int Id { get; set; }
        public string UnitNumber { get; set; }
        public int Floor { get; set; }
        public int Rooms { get; set; }
        public decimal RentPrice { get; set; }
        public string Status { get; set; }
        public int PropertyId { get; set; }
        public string PropertyName { get; set; } // لعرض اسم العقار في التفاصيل

        // بيانات الساكن والعقد
        public string TenantName { get; set; }
        public string TenantPhone { get; set; } // رقم الهاتف
        public DateTime? ContractStartDate { get; set; }
        public DateTime? ContractEndDate { get; set; }

        // حقول محسوبة للعرض
        public int DaysRemaining { get; set; }
        public int ContractProgress { get; set; }
        public string ContractDuration { get;   set; }
    }
}
