using BLL.DTOs.Property;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ProfEstate.Models.PropertyViewModel
{
    public class PropertyFormViewModel
    {
        public PropertyToCreateDTO Data { get; set; }
        public SelectList? OwnerList { get; set; }
    }
}
