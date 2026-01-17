using BLL.DTOs.LeaseContractDTO;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ProfEstate.Models.LeaseContractViewModel
{
    public class ContractViewModel
    {
        public LeaseContractToCreateDTO Data { get; set; }
        public SelectList? TenantsList { get; set; }
        public SelectList? VacantUnitList { get;set; }
    }
}
