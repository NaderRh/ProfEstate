using BLL.DTOs.Unit;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ProfEstate.Models.UnitViewModel
{
    public class UnitFormViewModel
    {
        public UnitToCreateDTO Data { get; set; }
        public SelectList? PropertiesList { get; set; }
    }
}
