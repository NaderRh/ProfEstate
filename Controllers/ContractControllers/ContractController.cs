using BLL.DTOs.LeaseContractDTO;
using BLL.Services.LeaseContractServices;
using BLL.Services.TenantServices;
using BLL.Services.Unit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ProfEstate.Models.LeaseContractViewModel;

namespace ProfEstate.Controllers.ContractControllers
{
    [Authorize]
    public class ContractsController : Controller
    {
        private readonly ILeaseContractService _contractService;
        private readonly ITenantService _tenantService;
        private readonly IUnitService _unitService;

        public ContractsController(ILeaseContractService contractService, ITenantService tenantService, IUnitService unitService)
        {
            _contractService = contractService;
            _tenantService = tenantService;
            _unitService = unitService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var contracts = await _contractService.GetAllContractsAsync();

            // فلترة للمالك والمستأجر ليروا عقودهم فقط (Security)
            if (User.IsInRole("Owner"))
            {
                // contracts = contracts.Where(...); // تطبق الفلترة حسب الـ AppUserId
            }

            return View(contracts);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            // 1. جلب البيانات (DTO) من السرفيس
            var dto = await _contractService.GetContractByIdAsync(id);

            if (dto == null) return NotFound();

            // 2. التحويل إلى ViewModel (Mapping)
            // نملأ البيانات يدوياً أو نستخدم AutoMapper لو معد مسبقاً
            var viewModel = new ContractDetailsViewModel
            {
                Id = dto.Id,
                ContractNumber = dto.ContractNumber,
                CreatedDate = dto.CreatedDate,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                IsActive = dto.IsActive,

                TenantName = dto.Tentant?.FullName,
                TenantPhone = dto.Tentant?.PhoneNumber,

                UnitNumber = dto.Unit?.UnitNumber,
                PropertyName = dto.Unit?.Property?.Name,

                MonthlyRent = dto.MonthlyRent,
                TotalContractAmount = dto.TotalContractAmount,
                SecurityDeposit = dto.SecurityDeposit,
                PaymentFrequency = dto.PaymentFrequency.ToString(), // تحويل Enum لنص

                DeductedDepositAmount = dto.DeductedDepositAmount,
                RefundedDepositAmount = dto.RefundedDepositAmount,
                TerminationReason = dto.TerminationReason,

                Installments = dto.Installments.ToList() // قائمة الأقساط
            };

            return View(viewModel);
        }

        // === إنشاء العقد (Create) ===
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var tenants = await _tenantService.GetAllTenantsAsync();
            var allUnits = await _unitService.GetAllUnitsAsync();
            var vacantUnits = allUnits.Where(u => u.Status == "Vacant").ToList();

            var viewModel = new ContractViewModel
            {
                Data = new LeaseContractToCreateDTO
                {
                    StartDate = DateTime.Now,
                    EndDate = DateTime.Now.AddYears(1),
                    PaymentFrequency = DAL.Common.Enums.PaymentFrequency.Monthly
                },
                TenantsList = new SelectList(tenants, "Id", "FullName"),
                VacantUnitList = new SelectList(vacantUnits.Select(u => new { Id = u.Id, Name = $"{u.UnitNumber} - {u.PropertyName}" }), "Id", "Name")
            };
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(ContractViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var result = await _contractService.CreateLeaseContractAsync(model.Data);
                    TempData["Success"] = "تم إنشاء العقد وتوليد الأقساط بنجاح.";
                    return RedirectToAction(nameof(Details), new { id = result.Id });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            // إعادة تعبئة القوائم عند الخطأ
            var tenants = await _tenantService.GetAllTenantsAsync();
            var allUnits = await _unitService.GetAllUnitsAsync();
            var vacantUnits = allUnits.Where(u => u.Status == "Vacant").ToList();

            model.TenantsList = new SelectList(tenants, "Id", "FullName", model.Data.TenantId);
            model.VacantUnitList = new SelectList(vacantUnits.Select(u => new { Id = u.Id, Name = $"{u.UnitNumber} - {u.PropertyName}" }), "Id", "Name", model.Data.UnitId);

            return View(model);
        }
        // === إنهاء وتصفية العقد (Terminate & Settle) ===
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Terminate(int id, decimal deductionAmount, string reason)
        {
            try
            {
                var dto = new TerminateContractDTO
                {
                    ContractId = id,
                    DeductionAmount = deductionAmount,
                    Reason = reason
                };

                var result = await _contractService.TerminateContractAsync(dto);

                if (result)
                {
                    TempData["Success"] = "تم إنهاء العقد وتصفية التأمين بنجاح. الوحدة الآن شاغرة.";
                }
                else
                {
                    TempData["Error"] = "لم يتم العثور على العقد أو أنه منتهي بالفعل.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"حدث خطأ: {ex.Message}";
            }

            return RedirectToAction(nameof(Details), new { id });
        }
        // دالة جديدة للبحث عن العقد بدلالة رقم الوحدة
        [HttpGet]
        public async Task<IActionResult> DetailsByUnit(int unitId)
        {
            // 1. نجلب كل العقود (يفضل عمل دالة خاصة في السرفيس لهذا الغرض للأداء، لكن هذا سيفي بالغرض حالياً)
            var contracts = await _contractService.GetAllContractsAsync();

            // 2. نبحث عن العقد "الساري" (Active) المرتبط بهذه الوحدة
            var activeContract = contracts.FirstOrDefault(c => c.Unit.Id == unitId && c.IsActive);

            if (activeContract == null)
            {
                TempData["Error"] = "لا يوجد عقد ساري لهذه الوحدة حالياً.";
                // نعيده لصفحة الوحدات أو الصفحة السابقة
                return RedirectToAction("Index", "Units"); // تأكد من اسم الكنترولر للوحدات
            }

            // 3. وجدنا العقد! نحوله لصفحة التفاصيل برقم العقد
            return RedirectToAction(nameof(Details), new { id = activeContract.Id });
        }
    }
}