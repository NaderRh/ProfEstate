using Microsoft.AspNetCore.Mvc;
using DAL.Presistence.Entities;
using DAL.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using BLL.Services.PaymentServices; // الاعتماد فقط على السرفيس
using BLL.DTOs.PaymentTransactionDTO;

namespace ProEstate.Controllers
{
    [Authorize]
    public class PaymentsController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IPaymentService _paymentService; // ✅ المصدر الوحيد للعمليات

        public PaymentsController(UserManager<AppUser> userManager, IPaymentService paymentService)
        {
            _userManager = userManager;
            _paymentService = paymentService;
        }

        // ===================== 1. سجل المعاملات (INDEX) =====================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var roles = await _userManager.GetRolesAsync(user);
            string userRole = roles.FirstOrDefault();

            // ✅ النقل للسرفيس: الـ Controller يطلب البيانات فقط ولا يعرف كيف تأتي
            var transactions = await _paymentService.GetAllTransactionsAsync(user.Id, userRole);

            return View(transactions);
        }

        // ===================== 2. التسجيل اليدوي (CREATE) =====================
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Create(int installmentId)
        {
            // ✅ حتى جلب القسط للعرض نطلبه من السرفيس
            var installment = await _paymentService.GetInstallmentByIdAsync(installmentId);
            if (installment == null) return NotFound();

            var model = new PaymentTransaction
            {
                RentInstallmentId = installmentId,
                AmountPaid = installment.Amount - installment.PaidAmount,
                TransactionDate = DateTime.Now,
                PaymentMethod = PaymentMethod.Cash
            };

            ViewBag.TotalAmount = installment.Amount;
            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PaymentTransaction model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // ✅ تحويل البيانات لـ DTO وإرسالها للسرفيس
                    var dto = new PaymentToCreateDTO
                    {
                        RentInstallmentId = model.RentInstallmentId,
                        AmountPaid = model.AmountPaid,
                        TransactionDate = model.TransactionDate,
                        PaymentMethod = model.PaymentMethod,
                        Notes = model.Notes,
                        ReferenceNumber = model.ReferenceNumber
                    };

                    await _paymentService.ProcessPaymentAsync(dto);
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            return View(model);
        }

        // ===================== 3. الحذف (DELETE) =====================
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            // ✅ السرفيس تتولى الحذف والتعديل على القسط
            bool result = await _paymentService.DeleteTransactionAsync(id);

            if (!result) return NotFound();

            return RedirectToAction(nameof(Index));
        }

        // ===================== 4. التحصيل اليدوي (Manual Confirm) =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmManualPayment(int id, string paymentMethod, string notes)
        {
            try
            {
                string adminUser = User.Identity?.Name ?? "Admin";
                // ✅ السرفيس تتولى كل شيء
                bool result = await _paymentService.ConfirmManualPaymentAsync(id, paymentMethod, notes, adminUser);

                if (result) TempData["Success"] = "تم تسجيل الدفع بنجاح ✅";
                else TempData["Error"] = "حدث خطأ أثناء العملية.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error: {ex.Message}";
            }

            return Redirect(Request.Headers["Referer"].ToString());
        }
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            // 1. معرفة من هو المستخدم الحالي
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var roles = await _userManager.GetRolesAsync(user);
            string userRole = roles.FirstOrDefault() ?? "Tenant"; // افتراضي

            // 2. طلب التفاصيل من السرفيس (مع التمرير الأمني)
            var transaction = await _paymentService.GetPaymentDetailsAsync(id, user.Id, userRole);

            // 3. إذا عادت null (إما غير موجودة أو محاولة دخول غير مصرح بها)
            if (transaction == null)
            {
                return NotFound(); // نرجع NotFound لإخفاء وجود السجل عن المتطفلين
            }

            return View(transaction);
        }
    }
}