namespace ProfEstate.Models.UnitViewModel
{
    public class UnitResultViewModel
    {
        public int Id { get; set; }
        public string UnitNumber { get; set; }
        public string PropertyName { get; set; }
        public string City { get; set; }
        public int Rooms { get; set; }
        public int Floor { get; set; }
        public decimal Price { get; set; } 
        public string Status { get; set; }
        public string OwnerName { get; set; }
    }
}
