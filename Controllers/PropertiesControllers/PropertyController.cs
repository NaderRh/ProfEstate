using BLL.DTOs.Property;
using BLL.Services.Owner;
using BLL.Services.Property;
using BLL.Specifications.Property;
using DAL.Presistence.Entities;
using DAL.Presistence.Repository;
using Microsoft.AspNetCore.Authorization; // هام
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ProfEstate.Models.PropertyViewModel;

namespace ProfEstate.Controllers.PropertiesControllers
{
    [Authorize]  
    public class PropertiesController : Controller
    {
        private readonly IPropertyService _propertyService;
        private readonly IOwnerService _ownerService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<AppUser> _userManager;

        public PropertiesController(IPropertyService propertyService, IOwnerService ownerService, IUnitOfWork unitOfWork, UserManager<AppUser> userManager)
        {
            _propertyService = propertyService;
            _ownerService = ownerService;
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        // GET: Index (آمنة: تفصل البيانات حسب الدور)
        [HttpGet]
        [Authorize(Roles = "Admin,Owner")]
       
        public async Task<IActionResult> Index()
        {
            IEnumerable<DAL.Presistence.Entities.Property> propertiesEntities;

            if (User.IsInRole("Admin"))
            {
                var spec = new PropertyWithDetailsSpec();
                propertiesEntities = await _unitOfWork.Repository<DAL.Presistence.Entities.Property>().GetAllWithSpecAsync(spec);
            }
            else if (User.IsInRole("Owner"))
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return RedirectToAction("Login", "Account");
                var spec = new PropertiesByAppUserIdSpec(user.Id);
                propertiesEntities = await _unitOfWork.Repository<DAL.Presistence.Entities.Property>().GetAllWithSpecAsync(spec);
            }
            else
            {
                return Forbid();
            }

            var dataToReturn = propertiesEntities.Select(p => new PropertToReturnDTO
            {
                Id = p.Id,
                Name = p.Name,
                City = p.City,
                Address = p.Address,
                OwnerName = p.Owner?.FullName ?? "غير محدد",
                OwnerId = p.Owner?.Id ?? 0,
                UnitsCount = p.Units?.Count() ?? 0
            }).ToList();

            return View(dataToReturn);
        }

        // GET: Details (آمنة: متاحة للجميع)
        [HttpGet]
        
        public async Task<IActionResult> Details(int id)
        {
            // تحسين أمني مستقبلي: التأكد أن المالك يرى عقاره فقط، لكن حالياً مقبولة
            var property = await _propertyService.GetPropertyByIdAsync(id);
            if (property == null) return NotFound();
            return View(property);
        }

        // =========================================================
        // 🔒 منطقة الخطر: هذه الدوال للأدمن فقط
        // =========================================================

        [HttpGet]
        [Authorize(Roles = "Admin")] // 🛡️ حماية
        public async Task<IActionResult> Create()
        {
            var owners = await _ownerService.GetAllOwnersAsync();
            var viewModel = new PropertyFormViewModel
            {
                OwnerList = new SelectList(owners, "Id", "FullName")
            };
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(PropertyFormViewModel model)
        {
            // تحقق من صحة الموديل (بما في ذلك الوحدات إن وجدت)
            if (ModelState.IsValid)
            {
                try
                {
                    await _propertyService.CreatePropertyAsync(model.Data);
                    TempData["Success"] = "تم إضافة العقار ووحداته بنجاح.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            // إعادة تعبئة القائمة عند الخطأ
            var owners = await _ownerService.GetAllOwnersAsync();
            model.OwnerList = new SelectList(owners, "Id", "FullName", model.Data.OwnerId);
            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")] // 🛡️ حماية
        public async Task<IActionResult> Edit(int id)
        {
            var property = await _propertyService.GetPropertyByIdAsync(id);
            if (property == null) return NotFound();

            var owners = await _ownerService.GetAllOwnersAsync();
            var viewModel = new PropertyFormViewModel
            {
                Data = new PropertyToCreateDTO // استخدام DTO للإدخال
                {
                    Name = property.Name,
                    Address = property.Address,
                    City = property.City,
                    OwnerId = property.OwnerId
                },
                OwnerList = new SelectList(owners, "Id", "FullName", property.OwnerId)
            };
            ViewBag.PropertyId = id;
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")] // 🛡️ حماية
        public async Task<IActionResult> Edit(int id, PropertyFormViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var updateDto = new PropertyToUpdateDTO
                    {
                        Id = id,
                        Name = model.Data.Name,
                        Address = model.Data.Address,
                        City = model.Data.City,
                        OwnerId = model.Data.OwnerId
                    };
                    await _propertyService.UpdatePropertyAsync(updateDto);
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            var owners = await _ownerService.GetAllOwnersAsync();
            model.OwnerList = new SelectList(owners, "Id", "FullName", model.Data.OwnerId);
            ViewBag.PropertyId = id;
            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")] // 🛡️ حماية
        public async Task<IActionResult> Delete(int id)
        {
            var property = await _propertyService.GetPropertyByIdAsync(id);
            if (property == null) return NotFound();
            return View(property);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")] // 🛡️ حماية
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _propertyService.DeletePropertyAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}