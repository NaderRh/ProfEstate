using BLL.DTOs.Account;
using BLL.Services.Auth;
using BLL.Services.Otp;
using BLL.Services.Profile;
using DAL.Presistence.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Web;
using BLL.Services.Email;
using BLL.DTOs;
using System.Security.Claims;


namespace ProfEstate.Controllers.Account
{
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;
        private readonly IProfileService _profileService;
        private readonly IOtpService _otpService; // الـ Service المعدل (Caching)
        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailSender _emailSender;

        public AccountController(
            IAuthService authService,
            IProfileService profileService,
            IOtpService otpService,
            SignInManager<AppUser> signInManager,
            UserManager<AppUser> userManager,
            IEmailSender emailSender)
        {
            _authService = authService;
            _profileService = profileService;
            _otpService = otpService;
            _signInManager = signInManager;
            _userManager = userManager;
            _emailSender = emailSender;
        }

        // ==========================================================
        // 1. التسجيل (Register)
        // ==========================================================
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity.IsAuthenticated) return RedirectToAction("Index", "Home");
            return View(new RegisterDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterDto model)
        {
            if (!ModelState.IsValid) return View(model);

            var (result, user, token) = await _authService.RegisterAsync(model);

            if (result.Succeeded)
            {
                await SendConfirmationEmailAsync(user, token);
                return View("RegistrationSuccess");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        // ==========================================================
        // 2. تسجيل الدخول (Login)
        // ==========================================================
        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            if (User.Identity.IsAuthenticated) return RedirectToAction("Index", "Home");
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginDto model, string returnUrl = null)
        {
            if (User.Identity.IsAuthenticated) return RedirectToAction("Index", "Home");
            returnUrl ??= Url.Content("~/");

            if (!ModelState.IsValid) return View(model);

            var user = await _authService.ValidateUserAsync(model);

            if (user == null)
            {
                // تحقق إضافي لمعرفة سبب الفشل (هل هو عدم تفعيل الإيميل؟)
                var checkUser = await _userManager.FindByEmailAsync(model.Email);
                if (checkUser != null && !await _userManager.IsEmailConfirmedAsync(checkUser))
                {
                    ModelState.AddModelError(string.Empty, "يجب تأكيد بريدك الإلكتروني أولاً.");
                    ViewBag.ShowResend = true; // لإظهار زر إعادة الإرسال
                    ViewBag.Email = model.Email;
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "البريد الإلكتروني أو كلمة المرور غير صحيحة.");
                }
                return View(model);
            }

            
            await _signInManager.SignInAsync(user, model.RememberMe);
            return LocalRedirect(returnUrl);
        }

        // ==========================================================
        // 3. تسجيل الخروج (Logout)
        // ==========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        // ==========================================================
        // 4. تأكيد الإيميل (Email Confirmation)
        // ==========================================================
        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
                return RedirectToAction("Index", "Home");

            var success = await _authService.ConfirmEmailAsync(userId, token);

            if (success) return View("ConfirmEmailSuccess");

            return View("Error");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendConfirmationEmail(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user != null && !await _userManager.IsEmailConfirmedAsync(user))
            {
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var encodedToken = HttpUtility.UrlEncode(token);
                await SendConfirmationEmailAsync(user, encodedToken);
            }
            TempData["SuccessMessage"] = "تم إرسال رابط التفعيل مرة أخرى.";
            return RedirectToAction("Login");
        }

        private async Task SendConfirmationEmailAsync(AppUser user, string token)
        {
            var link = Url.Action(nameof(ConfirmEmail), "Account", new { userId = user.Id, token }, Request.Scheme);
            string subject = "تأكيد حسابك - ProEstate";
            string body = $@"
                <div style='text-align: right; direction: rtl; font-family: Cairo;'>
                    <h2>مرحباً {user.FullName}</h2>
                    <p>شكراً لتسجيلك معنا. يرجى الضغط على الزر أدناه لتفعيل حسابك:</p>
                    <a href='{link}' style='background:#4361ee;color:white;padding:10px 20px;text-decoration:none;border-radius:5px;'>تأكيد الحساب</a>
                </div>";
            await _emailSender.SendEmailAsync(user.Email, subject, body);
        }


        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestEmailChange(ChangeEmailRequestDTO model)
        {
            if (!ModelState.IsValid) return RedirectToAction("Settings");
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                await _authService.InitiateEmailChangeAsync(userId, model.NewEmail);

                // الانتقال لصفحة التحقق
                var confirmDto = new ChangeEmailConfirmDTO { NewEmail = model.NewEmail };
                return View("VerifyEmailChange", confirmDto);
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Settings");
            }
        }

        // 1. تغيير الإيميل (مرحلة 2: التأكيد)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmEmailChange(ChangeEmailConfirmDTO model)
        {
            if (!ModelState.IsValid) return View("VerifyEmailChange", model);

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var result = await _authService.ConfirmEmailChangeAsync(userId, model.NewEmail, model.OtpCode);

            if (result.Succeeded)
            {
                await _signInManager.SignOutAsync(); // خروج لإجبار الدخول بالإيميل الجديد
                TempData["Success"] = "تم تغيير الإيميل. يرجى تسجيل الدخول مجدداً.";
                return RedirectToAction("Login");
            }

            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View("VerifyEmailChange", model);
        }

        // 2. تغيير الباسورد (مرحلة 1: الطلب)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestPasswordChange(ChangePasswordRequestDTO model)
        {
            // في هذه المرحلة لا نهتم بالـ OtpCode في الـ Validation
            if (string.IsNullOrEmpty(model.OldPassword) || string.IsNullOrEmpty(model.NewPassword))
                return RedirectToAction("Settings");

            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                await _authService.InitiatePasswordChangeAsync(userId, model.OldPassword);

                var confirmDto = new ChangePasswordConfirmDTO
                {
                    OldPassword = model.OldPassword,
                    NewPassword = model.NewPassword
                };
                return View("VerifyPasswordChange", confirmDto);
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Settings");
            }
        }

        // 2. تغيير الباسورد (مرحلة 2: التأكيد)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPasswordChange(ChangePasswordConfirmDTO model)
        {
            if (!ModelState.IsValid) return View("VerifyPasswordChange", model);
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var result = await _authService.ConfirmPasswordChangeAsync(userId, model.OldPassword, model.NewPassword, model.OtpCode);

            if (result.Succeeded)
            {
                TempData["Success"] = "تم تغيير كلمة المرور بنجاح.";
                return RedirectToAction("Settings");
            }

            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View("VerifyPasswordChange", model);
        }
        
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> SendSecurityOtp()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var otpCode = await _otpService.GenerateOtpAsync(user.Id, "SecurityCheck");

            string subject = "رمز التحقق الأمني 🛡️";
            string body = $"<p>رمز الأمان لتغيير إعدادات حسابك هو: <b>{otpCode}</b></p>";
            await _emailSender.SendEmailAsync(user.Email, subject, body);

            return Ok(new { message = "تم الإرسال." });
        }

    }
}