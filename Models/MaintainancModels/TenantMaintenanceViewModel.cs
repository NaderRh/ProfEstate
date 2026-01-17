namespace ProfEstate.Models.MaintainancModels
{
    public class TenantMaintenanceViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public DateTime Date { get; set; }
        public string Status { get; set; }
        public int StatusCode { get; set; }
        public string Description { get; set; } // ✅ للمودال
        public string ImageUrl { get; set; }
    }
}
