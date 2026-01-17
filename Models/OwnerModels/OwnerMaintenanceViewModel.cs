namespace ProfEstate.Models.OwnerModels
{
    public class OwnerMaintenanceViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string PropertyName { get; set; }
        public string UnitNumber { get; set; }
        public DateTime RequestDate { get; set; }
        public string Status { get; set; }
        public string Priority { get; set; }
        public string ImageUrl { get; set; }
        public string Description { get; set; }
    }
}
