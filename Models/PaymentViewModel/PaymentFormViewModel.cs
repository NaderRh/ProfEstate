using BLL.DTOs.PaymentTransactionDTO;

namespace ProfEstate.Models.PaymentViewModel
{
    public class PaymentFormViewModel
    {
        public PaymentToCreateDTO Data { get; set; } = new PaymentToCreateDTO();

        // بيانات للعرض فقط (Read-Only Context)
        public string TenantName { get; set; }
        public string UnitNumber { get; set; }
        public decimal InstallmentTotalAmount { get; set; }
        public decimal AlreadyPaidAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public DateTime DueDate { get; set; }

        // نحتاج معرف العقد للعودة إليه بعد الدفع
        public int LeaseContractId { get; set; }
    }
}
