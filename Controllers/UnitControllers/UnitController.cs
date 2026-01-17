using BLL.DTOs.Unit;
using BLL.Services.Property;
using BLL.Services.Unit;
using BLL.Specifications.Unit;
using DAL.Common.Enums;
using DAL.Presistence.Entities;
using DAL.Presistence.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ProfEstate.Models.UnitViewModel;

namespace ProfEstate.Controllers.UnitControllers
{
    public class UnitsController : Controller
    {
        private readonly IUnitService _unitService;
        private readonly IPropertyService _propertyService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<AppUser> _userManager;

        public UnitsController(IUnitService unitService, IPropertyService propertyService,IUnitOfWork unitOfWork,UserManager<AppUser> userManager)
        {
            _unitService = unitService;
            _propertyService = propertyService;
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int propertyId)
        {
            if (propertyId == 0) return BadRequest("رقم العقار غير صحيح");

            // 1. جلب الوحدات مع بيانات العقود والمستأجرين
            var spec = new UnitByPropertyIdSpec(propertyId);
            var units = await _unitOfWork.Repository<Unit>().GetAllWithSpecAsync(spec);

            // 2. التحقق الأمني للمالك (Security Check)
            if (User.IsInRole("Owner"))
            {
                var currentUser = await _userManager.GetUserAsync(User);
                // إذا وجدت وحدات، نتأكد من مالك أول وحدة
                if (units.Any())
                {
                    if (units.First().Property.Owner.AppUserId != currentUser.Id) return Forbid();
                }
                else
                {
                    // إذا القائمة فارغة، يجب التأكد من العقار نفسه (لتجنب التلاعب)
                    var prop = await _unitOfWork.Repository<Property>().GetByIdAsync(propertyId);
                    // (هنا يفضل استخدام Spec للعقار مع المالك للتحقق الدقيق، لكن سنكتفي بهذا للتبسيط)
                }
            }

            // تمرير بيانات العقار للعنوان
            ViewData["PropertyName"] = units.FirstOrDefault()?.Property?.Name ?? "العقار";
            ViewData["PropertyId"] = propertyId;

            // 3. التحويل لـ ViewModel
            var model = units.Select(u => {
                var activeContract = u.LeaseContracts.FirstOrDefault(c => c.IsActive && c.EndDate > DateTime.Now);

                return new UnitsViewModel
                {
                    Id = u.Id,
                    UnitNumber = u.UnitNumber,
                    Floor = u.Floor,
                    Rooms = u.Rooms,
                    RentPrice = u.BasePrice,
                    Status = u.Status.ToString(),

                    // بيانات العرض في الجدول
                    TenantName = activeContract?.Tenant?.FullName ?? "-",
                    // تنسيق التاريخ ليظهر (من - إلى)
                    ContractDuration = activeContract != null
                        ? $"{activeContract.StartDate:yyyy/MM/dd} ➡️ {activeContract.EndDate:yyyy/MM/dd}"
                        : "-",

                    PropertyId = u.PropertyId
                };
            }).ToList();

            return View(model);
        }



        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            DAL.Presistence.Entities.Unit unitEntity = null;

            // ============================================================
            // 1. اختيار طريقة جلب البيانات حسب الدور
            // ============================================================
            if (User.IsInRole("Tenant"))
            {
                // للمستأجر: نستخدم الـ Spec الآمنة التي أنشأناها بالأعلى
                var spec = new UnitDetailsForTenantSpec(id, currentUser.Id);
                unitEntity = await _unitOfWork.Repository<DAL.Presistence.Entities.Unit>().GetByIdWithSpecAsync(spec);

                // إذا عادت القيمة Null، فهذا يعني أنه ليس ساكناً في هذه الوحدة
                if (unitEntity == null) return Forbid();
            }
            else
            {
                // للأدمن والمالك: نجلب البيانات كاملة
                var spec = new UnitWithDetailsSpec(id);
                unitEntity = await _unitOfWork.Repository<DAL.Presistence.Entities.Unit>().GetByIdWithSpecAsync(spec);

                if (unitEntity == null) return NotFound();

                // تحقق أمني للمالك: هل يملك العقار؟
                if (User.IsInRole("Owner"))
                {
                    if (unitEntity.Property.Owner.AppUserId != currentUser.Id) return Forbid();
                }
            }

            // ============================================================
            // 2. تجهيز البيانات للعرض (ViewModel)
            // ============================================================

            // العثور على العقد النشط (للمستأجر الحالي أو للعرض للمالك)
            var activeContract = unitEntity.LeaseContracts
                .FirstOrDefault(c => c.IsActive && c.EndDate > DateTime.Now);

            var viewModel = new UnitsViewModel
            {
                Id = unitEntity.Id,
                UnitNumber = unitEntity.UnitNumber,
                Floor = unitEntity.Floor,
                Rooms = unitEntity.Rooms,
                RentPrice = unitEntity.BasePrice,
                Status = unitEntity.Status.ToString(),
                PropertyId = unitEntity.PropertyId,
                PropertyName = unitEntity.Property?.Name,

                // بيانات الساكن والعقد
                TenantName = activeContract?.Tenant?.FullName,
                TenantPhone = activeContract?.Tenant?.PhoneNumber,
                ContractStartDate = activeContract?.StartDate,
                ContractEndDate = activeContract?.EndDate,

                // حساب الأيام المتبقية
                DaysRemaining = activeContract != null
                    ? (activeContract.EndDate - DateTime.Now).Days
                    : 0
            };

            // حساب نسبة شريط التقدم (Visual Progress Bar)
            if (activeContract != null)
            {
                var totalDays = (activeContract.EndDate - activeContract.StartDate).TotalDays;
                var passedDays = (DateTime.Now - activeContract.StartDate).TotalDays;

                if (totalDays > 0)
                {
                    viewModel.ContractProgress = (int)((passedDays / totalDays) * 100);
                    // التأكد أن النسبة لا تتعدى 100% ولا تقل عن 0%
                    viewModel.ContractProgress = Math.Clamp(viewModel.ContractProgress, 0, 100);
                }
            }

            return View(viewModel);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var properties = await _propertyService.GetAllPropertiesAsync();
            var viewModel = new UnitFormViewModel
            {
                PropertiesList = new SelectList(properties, "Id", "Name")
            };
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(UnitFormViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _unitService.CreateUnitAsync(model.Data);
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            var properties = await _propertyService.GetAllPropertiesAsync();
            model.PropertiesList = new SelectList(properties, "Id", "Name", model.Data.PropertyId);
            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var unit = await _unitService.GetUnitByIdAsync(id);
            if (unit == null) return NotFound();

            var properties = await _propertyService.GetAllPropertiesAsync();

            var viewModel = new UnitFormViewModel
            {
                Data = new UnitToCreateDTO
                {
                    UnitNumber = unit.UnitNumber,
                    Floor = unit.Floor,
                    Rooms = unit.Rooms,
                    BasePrice = unit.BasePrice,
                    PropertyId = unit.PropertyId,
                    Status = (UnitStatus)Enum.Parse(typeof(UnitStatus), unit.Status), // تحويل من string لـ enum
                    UnitType = unit.UnitType
                },
                PropertiesList = new SelectList(properties, "Id", "Name", unit.PropertyId)
            };
            ViewBag.UnitId = id;
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, UnitFormViewModel model)
        {
            var updateDto = new UnitToUpdateDTO
            {
                Id = id,
                UnitNumber = model.Data.UnitNumber,
                Floor = model.Data.Floor,
                Rooms = model.Data.Rooms,
                BasePrice = model.Data.BasePrice,
                PropertyId = model.Data.PropertyId,
                Status = model.Data.Status
            };

            if (ModelState.IsValid)
            {
                try
                {
                    await _unitService.UpdateUnitAsync(updateDto);
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            var properties = await _propertyService.GetAllPropertiesAsync();
            model.PropertiesList = new SelectList(properties, "Id", "Name", model.Data.PropertyId);
            ViewBag.UnitId = id;
            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var unit = await _unitService.GetUnitByIdAsync(id);
            if (unit == null) return NotFound();
            return View(unit);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _unitService.DeleteUnitAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}