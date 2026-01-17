using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using ProfEstate.Models;
using BLL.Services.DashboardServices;
using BLL.Services.TenantServices;
namespace ProfEstate.Controllers.Dashboard;

using Microsoft.EntityFrameworkCore;
using ProEstate.DAL.Data;
using ProfEstate.Models.DashboardModel;

public class HomeController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly ITenantService _tenantService; // ”‰Õ «ÃÂ« ·«Õﬁ« ··ÊÕ… «·„” √Ã—
    private readonly ProEstateDbContext _dbContext;

    public HomeController(IDashboardService dashboardService, ITenantService tenantService,ProEstateDbContext dbContext)
    {
        _dashboardService = dashboardService;
        _tenantService = tenantService;
       _dbContext = dbContext;
    }
      
    public IActionResult Index()
    {
        // ≈–« ﬂ«‰ «·„” Œœ„ „”Ã·«° ÊÃÂÂ Õ”» œÊ—Â ›Ê—«
        if (User.Identity.IsAuthenticated)
        {
            if (User.IsInRole("Admin")) return RedirectToAction("Index", "Admin");
            if (User.IsInRole("Owner")) return RedirectToAction("Index", "Owner");
            if (User.IsInRole("Tenant")) return RedirectToAction("Index", "Tenants");
        }

        
        var stats = new LandingStateVM
        {
            // «” ⁄·«„«  ÕﬁÌﬁÌ… „‰ ﬁ«⁄œ… «·»Ì«‰« 
            TotalUsers = _dbContext.Users.Count(),
            TotalUnits = _dbContext.Units.Count(), // «› —÷  √‰ «·ÃœÊ· «”„Â Units
            ActiveContracts = _dbContext.LeaseContracts.Count(c => c.EndDate > DateTime.Now),
            CitiesCovered = _dbContext.Properties.Select(u => u.City).Distinct().Count()
        };

        return View("Landing" ,stats);  
    }

    // ’›Õ… «·Œÿ√ (··«” Œœ«„ «·⁄«„)
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View();
    }
    

    public IActionResult Privacy()
    {
        return View();
    }

    
}
