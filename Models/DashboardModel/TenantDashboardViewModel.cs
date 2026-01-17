using BLL.DTOs.PaymentTransactionDTO;
using DAL.Presistence.Entities;
using ProfEstate.Models.MaintainancModels;
using ProfEstate.Models.OwnerModels;


namespace ProfEstate.Models.DashboardModel
{
    public class TenantDashboardViewModel
    {

        public string UnitNumber { get; set; }
        public string PropertyName { get; set; }
        public DateTime ContractEndDate { get; set; }
        public decimal MonthlyRent { get; set; }
        public bool HasActiveContract { get; set; } = true;
        public List<ProfEstate.Models.PaymentViewModel.PaymentsViewModel> RecentPayments { get; set; } // للعرض في الجدول
        public List<TenantMaintenanceViewModel> RecentMaintenanceRequests { get; set; }
        public List<RecentActionViewModel> RecentActions { get; set; }
        public string NextInstallmentMonth { get; set; }
        public decimal NextInstallmentAmount { get; set; }
        public bool IsNextInstallmentOverdue { get; set; }
        public bool IsPaymentPending { get; set; }
    }
}
