using BLL.DTOs.MaintenanceDTO;
using BLL.DTOs.Owner;
using BLL.DTOs.PaymentTransactionDTO;
using BLL.DTOs.TenantDto; // DTOs
using BLL.Services.TenantServices;
using DAL.Presistence.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ProfEstate.Models.DashboardModel; // ViewModels
using ProfEstate.Models.MaintainancModels;
using ProfEstate.Models.OwnerModels;
using ProfEstate.Models.PaymentViewModel;
using System.Globalization;
using System.Security.Claims;

namespace ProfEstate.Controllers
{
    [Authorize]
    public class TenantsController : Controller
    {
        private readonly ITenantService _tenantService;
        private readonly UserManager<AppUser> _userManager;

        public TenantsController(ITenantService tenantService, UserManager<AppUser> userManager)
        {
            _tenantService = tenantService;
            _userManager = userManager;
        }

        // 1. Dashboard
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (User.IsInRole("Tenant"))
            {
                var user = await _userManager.GetUserAsync(User);

                // أ) جلب البيانات العامة (الجداول والتنبيهات)
                var dto = await _tenantService.GetDashboardDataAsync(user.Id);

                if (!dto.HasActiveContract) return View("NoContract");

                // ب) جلب ملخص القسط القادم (الدالة الآمنة الجديدة)
                // هذه الدالة لا ترمي Exception بل تعيد الحالة للعرض فقط
                var summary = await _tenantService.GetNextInstallmentSummaryAsync(user.Id);

                // Mapping DTO -> ViewModel
                var viewModel = new TenantDashboardViewModel
                {
                    // البيانات الأساسية
                    UnitNumber = dto.UnitNumber,
                    PropertyName = dto.PropertyName,
                    ContractEndDate = dto.ContractEndDate,
                    MonthlyRent = dto.MonthlyRent,

                    // ✅ البيانات المالية من الملخص الآمن
                    // نستخدم Null Coalescing (??) لتجنب الأخطاء إذا كانت null
                    NextInstallmentAmount = summary?.Amount ?? 0,
                    NextInstallmentMonth = summary?.DueDate?.ToString("MMMM yyyy", new CultureInfo("ar-EG")) ?? "-",
                    
                    // تحديد حالة التأخير للعرض باللون الأحمر
                    IsNextInstallmentOverdue = summary?.IsOverdue ?? false,

                    // جداول البيانات
                    RecentPayments = dto.RecentPayments.Select(p => new PaymentsViewModel
                    {
                        Id = p.Id,
                        AmountPaid = p.AmountPaid,
                        TransactionDate = p.TransactionDate,
                        Status = p.Status,
                        PaymentMethod = p.PaymentMethod,
                        Notes = p.Notes,
                        DeductionAmount = p.DeductionAmount,
                        DeductionReason = p.DeductionReason,
                        ReceiptImageUrl = p.ReceiptImageUrl
                    }).ToList(),

                    RecentMaintenanceRequests = dto.RecentMaintenanceRequests.Select(m => new TenantMaintenanceViewModel
                    {
                        Id = m.Id,
                        Title = m.Title,
                        Date = m.Date,
                        Status = m.Status,
                        StatusCode = m.StatusCode,
                        Description = m.Description,
                        ImageUrl = m.ImageUrl
                    }).ToList(),
                    RecentActions = dto.RecentActions.Select(a => new RecentActionViewModel
                    {
                        Type = a.Type,
                        Title = a.Title,
                        SubTitle = a.SubTitle,
                        LinkUrl = a.LinkUrl
                    }).ToList()
                };

                return View("Index", viewModel);
            }
            else if (User.IsInRole("Admin"))
            {
                var tenants = await _tenantService.GetAllTenantsAsync();
               
                return View("AdminList", tenants);
            }
            return Forbid();
        }

        // 2. Upload Receipt
        [HttpGet]
        [Authorize(Roles = "Tenant")]
        public async Task<IActionResult> UploadReceipt()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);

                // محاولة جلب البيانات (سيتم تطبيق القيود هنا)
                var dto = await _tenantService.GetUploadReceiptDataAsync(user.Id);

                // حالات خاصة
                if (dto == null)
                {
                    TempData["Error"] = "لا يوجد عقد ساري.";
                    return RedirectToAction("Index");
                }

                if (dto.Amount == 0)
                {
                    TempData["Success"] = "شكراً لك! جميع مستحقاتك مدفوعة.";
                    return RedirectToAction("Index");
                }

                // تعبئة القيمة الافتراضية للكاش
                dto.CashAmount = dto.Amount;

                return View(dto);
            }
            catch (Exception ex)
            {
                // 🛑 التقاط رسائل المنع (لم يحن الموعد / قيد المراجعة)
                // عرضها كتحذير وإعادة التوجيه للوحة التحكم
                TempData["Warning"] = ex.Message;
                return RedirectToAction("Index");
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadReceipt(UploadReceiptDTO model)
        {
            // 1. التحقق من صحة البيانات القادمة من الواجهة
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // 2. الحصول على معرف المستخدم الحالي
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                // 3. استدعاء السرفيس (الذي يحتوي الآن على كل المنطق والتحقق)
                var result = await _tenantService.UploadPaymentReceiptAsync(userId, model);

                if (result)
                {
                    // في حالة النجاح
                    TempData["Success"] = "تم إرسال إيصال الدفع بنجاح، وهو الآن قيد المراجعة.";
                    return RedirectToAction("Index");
                }
                else
                {
                    // في حالة فشل غامض (نادراً ما يحدث لأن السرفيس يرمي استثناءات)
                    ModelState.AddModelError("", "فشلت العملية، يرجى المحاولة مرة أخرى.");
                }
            }
            catch (Exception ex)
            {
                // ✅ هذا الجزء الأهم: التقاط رسالة الخطأ القادمة من السرفيس
                // مثل: "يوجد إيصال قيد المراجعة بالفعل"
                TempData["Error"] = ex.Message;

                // إعادة التوجيه للرئيسية ليرى المستخدم الرسالة
                return RedirectToAction("Index");
            }

            // في حالة وجود خطأ في الـ ModelState نعود لنفس الصفحة
            return View(model);
        }

        // 3. Maintenance
        [HttpGet]
        [Authorize(Roles = "Tenant")]
        public IActionResult CreateMaintenance() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Tenant")]
        public async Task<IActionResult> CreateMaintenance(MaintenanceRequestDTO dto)
        {
            var user = await _userManager.GetUserAsync(User);
            if (ModelState.IsValid)
            {
                try
                {
                    await _tenantService.CreateMaintenanceRequestAsync(user.Id, dto);
                    TempData["Success"] = "تم إرسال الطلب.";
                    return RedirectToAction("Index");
                }
                catch (Exception ex) { TempData["Error"] = ex.Message; }
            }
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Tenant")]
        public async Task<IActionResult> ConfirmMaintenance(int id, bool isConfirmed, string feedback)
        {
            try
            {
                await _tenantService.ConfirmMaintenanceAsync(id, isConfirmed, feedback);
                TempData[isConfirmed ? "Success" : "Warning"] = isConfirmed ? "تم تأكيد الإصلاح." : "تم إعادة فتح الطلب.";
            }
            catch (Exception ex) { TempData["Error"] = ex.Message; }
            return RedirectToAction("Index");
        }

        // 4. Contact Owner (With POST Action) ✅
        [HttpGet]
        [Authorize(Roles = "Tenant")]
        public async Task<IActionResult> ContactOwner()
        {
            var user = await _userManager.GetUserAsync(User);
            var dto = await _tenantService.GetOwnerContactInfoAsync(user.Id);
            if (dto == null) return RedirectToAction("Index");
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Tenant")]
        public async Task<IActionResult> SendMessageToOwner(ContactOwnerMessageDTO model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (ModelState.IsValid)
            {
                try
                {
                    await _tenantService.SendMessageToOwnerAsync(user.Id, model);
                    TempData["Success"] = "تم الإرسال.";
                    return RedirectToAction("ContactOwner");
                }
                catch (Exception ex) { TempData["Error"] = ex.Message; }
            }
            // Reload data on error
            var ownerInfo = await _tenantService.GetOwnerContactInfoAsync(user.Id);
            return View("ContactOwner", ownerInfo);
        }

        // 5. Download Receipt (Secure) ✅
        public async Task<IActionResult> DownloadReceipt(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            // Pass User ID for security
            var file = await _tenantService.GetReceiptFileAsync(id, user.Id);
            if (file == null) return NotFound();
            return File(file.FileBytes, file.ContentType, file.FileName);
        }
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View(new TenantToCreateDTO());
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TenantToCreateDTO model)
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                await _tenantService.CreateTenantAsync(model);
                TempData["Success"] = "تمت الإضافة وإنشاء الحساب بنجاح.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        // --- Edit ---
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            // جلب البيانات الحالية
            var tenant = await _tenantService.GetTenantByIdAsync(id);
            if (tenant == null) return NotFound();

            // تحويل ReturnDTO إلى UpdateDTO للعرض في الفورم
            var updateDto = new TenantToUpdateDTO
            {
                Id = tenant.Id,
                FullName = tenant.FullName,
                NationalId = tenant.NationalId,
                PhoneNumber = tenant.PhoneNumber,
                JobTitle = tenant.JobTitle
            };

            return View(updateDto);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(TenantToUpdateDTO model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // استدعاء السرفيس للتعديل
                    await _tenantService.UpdateTenantAsync(model);
                    TempData["Success"] = "تم تعديل بيانات المستأجر بنجاح";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            return View(model);
        }

        // --- Delete ---
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var result = await _tenantService.DeleteTenantAsync(id);
                if (result)
                {
                    TempData["Success"] = "تم حذف المستأجر بنجاح";
                }
                else
                {
                    TempData["Error"] = "لم يتم العثور على المستأجر";
                }
            }
            catch (Exception ex)
            {
                // قد يحدث خطأ Foreign Key إذا كان للمستأجر عقود
                TempData["Error"] = "لا يمكن حذف هذا المستأجر لارتباطه بعقود أو بيانات أخرى.";
            }

            return RedirectToAction(nameof(Index));
        }

        // --- Details (Optional) ---
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Details(int id)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(id);
            if (tenant == null) return NotFound();
            return View(tenant);
        }
    }
}