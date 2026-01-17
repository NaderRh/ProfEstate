namespace ProfEstate.Models.MaintainancModels
{
    public class MaintenanceFormViewModel
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public IFormFile? ProblemImage { get; set; }
    }
}
