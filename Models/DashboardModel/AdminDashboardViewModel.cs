using BLL.DTOs.DashboardDTO;
using BLL.DTOs.LeaseContractDTO;
using BLL.DTOs.MaintenanceDTO;

namespace ProfEstate.Models.DashboardModel
{
    public class AdminDashboardViewModel
    {
        public int TotalOwners { get; set; }
        public int TotalTenants { get; set; }
        public int TotalProperties { get; set; }
        public int TotalActiveContracts { get; set; }
        public decimal TotalExpectedMonthlyRevenue { get; set; }
        public double OccupancyRate { get; set; } 
        public List<ExpiringContractDTO> ExpiringContracts { get; set; } = new List<ExpiringContractDTO>();
        public int PendingMaintenanceRequests { get; set; }
        public List<DashboardTerminationDTO> RecentTerminations { get; set; } = new List<DashboardTerminationDTO>();
        public List<MaintenanceRequestInfoDTO> PendingMaintenanceList { get; set; } = new List<MaintenanceRequestInfoDTO>();
    }
}
