using BLL.DTOs.InstallmentDTO;
using DAL.Common.Enums;

namespace ProfEstate.Models.LeaseContractViewModel
{
    public class ContractDetailsViewModel
    {
        public int Id { get; set; }
        public string ContractNumber { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsActive { get; set; }

        public string TenantName { get; set; }
        public string TenantPhone { get; set; }

        public string UnitNumber { get; set; }
        public string PropertyName { get; set; }

        public decimal MonthlyRent { get; set; }
        public decimal TotalContractAmount { get; set; }
        public decimal SecurityDeposit { get; set; }
        public string PaymentFrequency { get; set; }

        // بيانات التصفية (في حال كان منهياً)
        public decimal? DeductedDepositAmount { get; set; }
        public decimal? RefundedDepositAmount { get; set; }
        public string TerminationReason { get; set; }

        // قائمة الأقساط
        public List<RentInstallmentDTO> Installments { get; set; }

        // === خصائص للعرض فقط (Display Logic) ===
        // هذه ميزة الـ ViewModel، نحسب الأشياء هنا ليبقى الـ View نظيفاً
        public double DurationInMonths => Math.Round((EndDate - StartDate).TotalDays / 30, 1);

        public int PaidInstallmentsCount => Installments?.Count(i => i.Status == InstallmentStatus.Paid) ?? 0;

        public decimal TotalPaidAmount => Installments?.Sum(i => i.AmountPaid) ?? 0;

        public decimal CompletionPercentage => TotalContractAmount > 0
            ? Math.Round((TotalPaidAmount / TotalContractAmount) * 100, 0)
            : 0;
    }
}
