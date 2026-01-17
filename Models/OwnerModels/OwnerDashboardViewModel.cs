using BLL.DTOs.PaymentTransactionDTO;

namespace ProfEstate.Models.OwnerModels
{
    public class OwnerDashboardViewModel
    {

        public int TotalUnits { get; set; }
        public int OccupiedUnits { get; set; }
        public double OccupancyRate { get; set; }
        public decimal TotalMonthlyRevenue { get; set; }
        public int ExpiringContractsCount { get; set; }

        // ✅✅ الحقول الناقصة
        public List<decimal> MonthlyRevenueData { get; set; }
        public List<string> RevenueMonths { get; set; }

        public List<OwnerMaintenanceViewModel> RecentMaintenanceRequests { get; set; }
        public List<RecentActionViewModel> RecentActions { get; set; }
        public List<PaymentTransactionsDTO> PendingPayments { get; set; } = new List<PaymentTransactionsDTO>();
        public decimal TotalNetProfit { get; set; } // كارت صافي الربح الجديد
        public List<decimal> MonthlyNetProfitData { get; set; } // بيانات الخط الثاني في الرسم البياني
        public List<decimal> MonthlyGrossRevenueData { get; set; }
    }
}
 