using DAL.Common.Enums;

namespace ProfEstate.Models.UnitViewModel
{
    public class UnitSearchViewModel
    {
        public string? City { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public int? Rooms { get; set; }
        public int? Floor { get; set; }
        public UnitStatus? Status { get; set; }
        public List<UnitResultViewModel> Results { get; set; } = new List<UnitResultViewModel>();
    }
}
