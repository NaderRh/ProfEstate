using BLL.DTOs.Owner;
using BLL.Services.Owner;
using DAL.Presistence.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ProfEstate.Models.OwnerModels;
using System.Security.Claims;

namespace ProfEstate.Controllers
{
    [Authorize]
    public class OwnerController : Controller
    {
        private readonly IOwnerService _ownerService;
        private readonly UserManager<AppUser> _userManager;

        public OwnerController(IOwnerService ownerService, UserManager<AppUser> userManager)
        {
            _ownerService = ownerService;
            _userManager = userManager;
        }

        // 1. Dashboard (Index)
        #region Owner
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (User.IsInRole("Owner"))
            {
                var user = await _userManager.GetUserAsync(User);
                var dto = await _ownerService.GetDashboardDataAsync(user.Id);
                var pendingPayments = await _ownerService.GetPendingPaymentsAsync(user.Id);

                var viewModel = new OwnerDashboardViewModel
                {
                    TotalUnits = dto.TotalUnits,
                    OccupiedUnits = dto.OccupiedUnits,
                    OccupancyRate = dto.OccupancyRate,
                    TotalMonthlyRevenue = dto.TotalMonthlyRevenue,
                    ExpiringContractsCount = dto.ExpiringContractsCount,
                    RevenueMonths = dto.RevenueMonths,
                    PendingPayments = pendingPayments.ToList(),
                    MonthlyGrossRevenueData = dto.MonthlyGrossRevenueData,
                    MonthlyNetProfitData = dto.MonthlyNetProfitData,
                    TotalNetProfit = dto.TotalNetProfit,
                    RecentMaintenanceRequests = dto.RecentMaintenanceRequests.Select(m => new OwnerMaintenanceViewModel
                    {
                        Id = m.Id,
                        Title = m.Title,
                        PropertyName = m.PropertyName,
                        UnitNumber = m.UnitNumber,
                        RequestDate = m.RequestDate,
                        Status = m.Status,
                        ImageUrl = m.ImageUrl,
                        Description = m.Description
                    }).ToList(),
                    RecentActions = dto.RecentActions.Select(a => new RecentActionViewModel { Type = a.Type, Title = a.Title, SubTitle = a.SubTitle ,LinkUrl=a.LinkUrl}).ToList()
                };
                return View("Index", viewModel);
            }
            else if (User.IsInRole("Admin"))
            {
                var owners = await _ownerService.GetAllOwnersAsync();
                return View("AdminList", owners);
            }
            return Forbid();
        }


        // 2. Maintenance Details Page (View)
        [HttpGet]
        
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> MaintenanceDetails(int id)
        {
            var dto = await _ownerService.GetMaintenanceDetailsAsync(id);
            if (dto == null) return NotFound();

            // Mapping
            var vm = new OwnerMaintenanceDetailsViewModel
            {
                Id = dto.Id,
                Title = dto.Title,
                Description = dto.Description,
                ImageUrl = dto.ImageUrl,
                RequestDate = dto.RequestDate,
                Status = dto.Status,
                Priority = dto.Priority,
                PropertyName = dto.PropertyName,
                UnitNumber = dto.UnitNumber,
                TenantName = dto.TenantName,
                TenantPhone = dto.TenantPhone
            };

            return View(vm);
        }

        // 3. Update Status (Action)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> UpdateMaintenanceStatus(int id, string status)
        {
            try
            {
                var result = await _ownerService.UpdateMaintenanceStatusAsync(id, status);
                if (result) TempData["Success"] = "تم تحديث حالة الطلب.";
                else TempData["Error"] = "فشل التحديث.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message; // لعرض رسالة "المستأجر فقط يغلق الطلب"
            }

            // العودة للصفحة التي جاء منها (Referer) أو الـ Index
            return RedirectToAction("Index");
        }
        // 4. Download Report (Logic)
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> ConfirmPayment(int transactionId, bool decision, string rejectionReason)
        {
            try
            {
                var result = await _ownerService.ProcessPaymentAsync(transactionId, decision, rejectionReason);

                if (result)
                {
                    TempData["Success"] = decision ? "تم تأكيد الدفعة وتحديث الرصيد." : "تم رفض الدفعة وإشعار المستأجر.";
                }
                else
                {
                    TempData["Error"] = "حدث خطأ أثناء معالجة الطلب.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"خطأ: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // داخل OwnerController.cs

        [HttpGet]
        [Authorize(Roles = "Admin,Owner")]
        public async Task<IActionResult> DownloadReport()
        {
            try
            {
                // 1. مين الزبون؟
                // بنعرف مين اللي داس على الزرار عشان نجيب بياناته هو مش بيانات حد تاني.
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                // 2. اطلب الأوردر من المطبخ
                // بننادي على الدالة اللي شرحناها فوق، وبيرجعلنا "العلبة" (fileBytes).
                var fileBytes = await _ownerService.GenerateFinancialReportAsync(userId);

                // 3. سمي الملف
                // بنعمل اسم شيك للملف، وبنحط فيه التاريخ عشان الزبون يعرف ده تقرير يوم كام.
                // مثلاً: Financial_Report_2023-10-25.csv
                string fileName = $"Financial_Report_{DateTime.Now:yyyy-MM-dd}.csv";

                // 4. سلم الطلب (Return File)
                // دي اللحظة اللي المتصفح بيبدأ فيها التحميل.
                // - fileBytes: محتوى الملف.
                // - "text/csv": ده نوع الملف (MIME Type). بنعرف المتصفح إن ده ملف جداول مش صورة ولا فيديو.
                // - fileName: الاسم اللي هيتحفظ بيه على الجهاز.
                return File(fileBytes, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                // لو حصلت مصيبة (السيرفر وقع، الداتا باظت)، رجعه للصفحة الرئيسية وقوله "حصل خطأ".
                TempData["Error"] = "حدث خطأ أثناء تحميل التقرير.";
                return RedirectToAction("Index");
            }
        }
        #endregion
        #region Admin
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View(new OwnerToCreateDTO());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(OwnerToCreateDTO model) // أو TenantToCreateDTO
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                await _ownerService.CreateOwnerAsync(model); // أو _tenantService
                TempData["Success"] = "تمت الإضافة وإنشاء الحساب بنجاح.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var owner = await _ownerService.GetOwnerByIdAsync(id);
            if (owner == null) return NotFound();

            var updateDto = new OwnerToUpdateDTO
            {
                Id = owner.Id,
                FullName = owner.FullName,
                NationalId = owner.NationalId,
                PhoneNumber = owner.PhoneNumber,
                Email = owner.Email
            };
            return View(updateDto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(OwnerToUpdateDTO model)
        {
            if (ModelState.IsValid)
            {
                await _ownerService.UpdateOwnerAsync(model);
                // تحديث Identity User أيضاً
                var ownerDto = await _ownerService.GetOwnerByIdAsync(model.Id);
                if (!string.IsNullOrEmpty(ownerDto.AppUserId))
                {
                    var user = await _userManager.FindByIdAsync(ownerDto.AppUserId);
                    if (user != null)
                    {
                        user.FullName = model.FullName; user.PhoneNumber = model.PhoneNumber;
                        await _userManager.UpdateAsync(user);
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var ownerDto = await _ownerService.GetOwnerByIdAsync(id);
                await _ownerService.DeleteOwnerAsync(id); // سيتحقق من العقارات أولاً

                if (ownerDto != null && !string.IsNullOrEmpty(ownerDto.AppUserId))
                {
                    var user = await _userManager.FindByIdAsync(ownerDto.AppUserId);
                    if (user != null) await _userManager.DeleteAsync(user);
                }
                TempData["Success"] = "تم الحذف بنجاح.";
            }
            catch (Exception ex) { TempData["Error"] = ex.Message; }
            return RedirectToAction(nameof(Index));
        }
    }
    #endregion

}