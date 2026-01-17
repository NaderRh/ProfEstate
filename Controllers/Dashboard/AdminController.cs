using BLL.DTOs.LeaseContractDTO;
using BLL.DTOs.Unit;
using BLL.Services.Admin;
using BLL.Services.Unit;
using BLL.Specifications.LeaseContractSpecfications;
using BLL.Specifications.Unit;
using DAL.Presistence.Entities;
using DAL.Presistence.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProEstate.DAL.Data;
using ProfEstate.Models.DashboardModel;
using ProfEstate.Models.UnitViewModel;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ProEstateDbContext _context;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<AppUser> _userManager;
    private readonly IAdminService _adminService;
    

    public AdminController(ProEstateDbContext context,IUnitOfWork unitOfWork,UserManager<AppUser> userManager,IAdminService adminService) 
    {
        _context = context;
      _unitOfWork = unitOfWork;
        _userManager = userManager;
        _adminService = adminService;
        
    }

    [Authorize(Roles = "Admin")]

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var stats = await _adminService.GetDashboardStatisticsAsync();
        var expiringList = await _adminService.GetExpiringContractsAsync(30);
        var pendingMaintenance = await _adminService.GetPendingMaintenanceAsync();

        var viewModel = new AdminDashboardViewModel
        {
            TotalOwners = stats.TotalOwners,
            TotalTenants = stats.TotalTenants,
            TotalProperties = stats.TotalProperties,
            TotalActiveContracts = stats.TotalActiveContracts,
            ExpiringContracts = expiringList,

            // ✅ ربط البيانات الجديدة
            TotalExpectedMonthlyRevenue = stats.TotalExpectedMonthlyRevenue,
            OccupancyRate = stats.OccupancyRate,
            PendingMaintenanceRequests = stats.PendingMaintenanceRequests,
            PendingMaintenanceList=pendingMaintenance
        };

        return View(viewModel);
    }

    // ✅ دالة البحث المعدلة لتدعم AJAX
    [HttpGet]
    public async Task<IActionResult> Inventory([FromQuery]UnitSearchViewModel searchModel)
     {
        var criteria = new UnitSearchCriteriaDTO
        {
            City = searchModel.City,
            MinPrice = searchModel.MinPrice,
            MaxPrice = searchModel.MaxPrice,
            Rooms = searchModel.Rooms,
            Floor = searchModel.Floor,
            Status = searchModel.Status
        };

        var resultsDto = await _adminService.GetInventoryAsync(criteria);

        searchModel.Results = resultsDto.Select(r => new UnitResultViewModel
        {
            Id = r.Id,
            UnitNumber = r.UnitNumber,
            PropertyName = r.PropertyName,
            City = r.City,
            Rooms = r.Rooms,
            Floor = r.Floor,
            Price = r.BasePrice,
            Status = r.Status,
            OwnerName = r.OwnerName
        }).ToList();

        // ✅ السطر السحري للبحث اللحظي:
        // إذا كان الطلب AJAX، أعد الجدول فقط (Partial View)
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            return PartialView("_UnitInventoryTable", searchModel);
        }

        // إذا كان طلباً عادياً، أعد الصفحة كاملة
        return View(searchModel);
    }
} 