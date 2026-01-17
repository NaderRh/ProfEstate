namespace ProfEstate.Models.OwnerModels
{
    public class RecentActionViewModel
    {
        public string Title { get; set; }
        public string SubTitle { get; set; }
        public string Type { get; set; } // "Warning", "Info", "Success"
        public string LinkUrl { get; set; }
    }
}
