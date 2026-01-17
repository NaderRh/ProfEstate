namespace ProfEstate.Models.DashboardModel
{
    public class LandingStateVM
    {
        public int TotalUsers { get; set; }      // عدد المسجلين
        public int TotalUnits { get; set; }      // عدد الوحدات المدارة
        public int ActiveContracts { get; set; } // عدد العقود السارية
        public int CitiesCovered { get; set; }   // عدد المدن المغطاة
    }
}
