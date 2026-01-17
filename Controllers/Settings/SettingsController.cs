using BLL.DTOs.Account;
using BLL.Services.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ProfEstate.Controllers
{
    [Authorize]
    public class SettingsController : Controller
    {
        private readonly IProfileService _profileService;

        public SettingsController(IProfileService profileService)
        {
            _profileService = profileService;
        }

        // GET: عرض الإعدادات
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var settings = await _profileService.GetUserSettingsAsync(userId);

            if (settings == null) return NotFound();

            return View(settings);
        }

        // 1. تحديث الصورة
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAvatar(IFormFile ProfileImage)
        {
            if (ProfileImage == null) return RedirectToAction("Index");

            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                await _profileService.UpdateProfileImageAsync(userId, ProfileImage);
                TempData["Success"] = "تم تحديث الصورة الشخصية بنجاح.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("Index");
        }

        // 2. تحديث المعلومات الأساسية
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateBasicInfo(UpdateBasicInfoDTO model)
        {
            if (!ModelState.IsValid) return await ReloadIndexView();

            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var result = await _profileService.UpdateBasicInfoAsync(userId, model);

                if (result.Succeeded)
                {
                    TempData["Success"] = "تم تحديث البيانات بنجاح.";
                    return RedirectToAction("Index");
                }

                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "حدث خطأ غير متوقع.");
            }

            return await ReloadIndexView();
        }

      
       

        private async Task<IActionResult> ReloadIndexView()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var settings = await _profileService.GetUserSettingsAsync(userId);
            return View("Index", settings);
        }
    }
}