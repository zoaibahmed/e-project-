using GiveAid.Models;
using GiveAid.Services;
using GiveAid.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace GiveAid.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IEmailService _emailService;
        private readonly IMemoryCache _cache;

        [ActivatorUtilitiesConstructor]
        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            IEmailService emailService,
            IMemoryCache cache)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _emailService = emailService;
            _cache = cache;
        }

        // GET: /Account/Register
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Dashboard", "User");
            }
            return View();
        }

        // POST: /Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var existingUser = await _userManager.FindByEmailAsync(model.Email);
                if (existingUser != null)
                {
                    ModelState.AddModelError("Email", "An account with this email address already exists.");
                    return View(model);
                }

                string normalizedEmail = model.Email.Trim().ToLowerInvariant();

                // Cache registration payload (15 min TTL)
                _cache.Set($"PendingReg_{normalizedEmail}", model, TimeSpan.FromMinutes(15));

                // Redirect to security verification & OTP screen
                return RedirectToAction("VerifyOtp", new { email = model.Email, purpose = "Register", rememberMe = model.RememberMe });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"An unexpected error occurred: {ex.Message}");
                return View(model);
            }
        }

        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Admin"))
                {
                    return RedirectToAction("Index", "Admin");
                }
                return RedirectToAction("Dashboard", "User");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user == null)
                {
                    ModelState.AddModelError(string.Empty, "Invalid email or password.");
                    return View(model);
                }

                if (!user.IsActive)
                {
                    ModelState.AddModelError(string.Empty, "Your account has been deactivated. Please contact support.");
                    return View(model);
                }

                var passwordCheck = await _signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: false);
                if (!passwordCheck.Succeeded)
                {
                    ModelState.AddModelError(string.Empty, "Invalid email or password.");
                    return View(model);
                }

                // Direct login bypass without OTP for user@giveaid.org
                if (user.Email != null && user.Email.Equals("user@giveaid.org", StringComparison.OrdinalIgnoreCase))
                {
                    await _signInManager.SignInAsync(user, isPersistent: model.RememberMe);
                    if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                    {
                        return Redirect(model.ReturnUrl);
                    }
                    if (await _userManager.IsInRoleAsync(user, "Admin"))
                    {
                        return RedirectToAction("Index", "Admin");
                    }
                    return RedirectToAction("Dashboard", "User");
                }

                // Redirect to security verification & OTP screen
                return RedirectToAction("VerifyOtp", new { email = user.Email, purpose = "Login", rememberMe = model.RememberMe, returnUrl = model.ReturnUrl });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"An error occurred during sign in: {ex.Message}");
                return View(model);
            }
        }

        // GET: /Account/VerifyOtp
        [HttpGet]
        public IActionResult VerifyOtp(string email, string purpose = "Login", bool rememberMe = false, string? returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return RedirectToAction("Login");
            }

            var model = new VerifyOtpViewModel
            {
                Email = email,
                Purpose = purpose,
                RememberMe = rememberMe,
                ReturnUrl = returnUrl
            };

            return View(model);
        }

        // POST: /Account/SendOtp (Called when Cloudflare Turnstile security check is passed)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendOtp(string email, string purpose = "Login")
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return Json(new { success = false, message = "Email address is required." });
            }

            try
            {
                string normalizedEmail = email.Trim().ToLowerInvariant();
                string otpCode = GenerateSecureOtp();
                string recipientName = "Valued Member";

                if (purpose == "Register")
                {
                    if (_cache.TryGetValue($"PendingReg_{normalizedEmail}", out RegisterViewModel? regModel) && regModel != null)
                    {
                        recipientName = $"{regModel.FirstName} {regModel.LastName}";
                    }
                    _cache.Set($"Otp_Register_{normalizedEmail}", otpCode, TimeSpan.FromMinutes(10));
                }
                else
                {
                    var user = await _userManager.FindByEmailAsync(email);
                    if (user != null)
                    {
                        recipientName = user.FullName;
                    }
                    _cache.Set($"Otp_Login_{normalizedEmail}", otpCode, TimeSpan.FromMinutes(10));
                }

                // Dispatch OTP via Gmail SMTP
                await _emailService.SendOtpVerificationEmailAsync(email, recipientName, otpCode, purpose);

                return Json(new { 
                    success = true, 
                    message = $"Security check passed! A 6-digit code has been dispatched to {email}." 
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Failed to dispatch verification code: {ex.Message}" });
            }
        }

        // POST: /Account/VerifyOtp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyOtp(VerifyOtpViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string normalizedEmail = model.Email.Trim().ToLowerInvariant();
            string cacheKey = model.Purpose == "Register" 
                ? $"Otp_Register_{normalizedEmail}" 
                : $"Otp_Login_{normalizedEmail}";

            if (!_cache.TryGetValue(cacheKey, out string? cachedOtp) || string.IsNullOrEmpty(cachedOtp))
            {
                ModelState.AddModelError(string.Empty, "Your verification code has expired or was not yet sent. Please complete the security check.");
                return View(model);
            }

            if (!string.Equals(cachedOtp.Trim(), model.OtpCode.Trim(), StringComparison.Ordinal))
            {
                ModelState.AddModelError("OtpCode", "Invalid verification code. Please check your email and try again.");
                return View(model);
            }

            // OTP is valid - Remove from cache
            _cache.Remove(cacheKey);

            if (model.Purpose == "Register")
            {
                if (!_cache.TryGetValue($"PendingReg_{normalizedEmail}", out RegisterViewModel? regModel) || regModel == null)
                {
                    ModelState.AddModelError(string.Empty, "Registration session expired. Please register again.");
                    return RedirectToAction("Register");
                }

                _cache.Remove($"PendingReg_{normalizedEmail}");

                var user = new ApplicationUser
                {
                    UserName = regModel.Email,
                    Email = regModel.Email,
                    FirstName = regModel.FirstName,
                    LastName = regModel.LastName,
                    PhoneNumber = regModel.Phone,
                    DateOfBirth = regModel.DateOfBirth,
                    Gender = regModel.Gender,
                    Address = regModel.Address,
                    City = regModel.City,
                    Occupation = regModel.Occupation,
                    Organization = regModel.Organization,
                    Qualification = regModel.Qualification,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                var createResult = await _userManager.CreateAsync(user, regModel.Password);
                if (!createResult.Succeeded)
                {
                    foreach (var err in createResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, err.Description);
                    }
                    return View(model);
                }

                if (!await _roleManager.RoleExistsAsync("User"))
                {
                    await _roleManager.CreateAsync(new IdentityRole("User"));
                }
                await _userManager.AddToRoleAsync(user, "User");

                // Sign in with persistent cookie if RememberMe was checked
                await _signInManager.SignInAsync(user, isPersistent: model.RememberMe);

                // Send Welcome Email
                try
                {
                    await _emailService.SendWelcomeEmailAsync(user.Email!, user.FullName);
                }
                catch { }

                TempData["SuccessMessage"] = $"Registration complete! Welcome to Give-AID, {user.FirstName}.";
                return RedirectToAction("Dashboard", "User");
            }
            else // Login
            {
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user == null)
                {
                    ModelState.AddModelError(string.Empty, "User account not found.");
                    return View(model);
                }

                // If RememberMe checked: isPersistent = true. If unchecked: session cookie (expires when browser is closed).
                await _signInManager.SignInAsync(user, isPersistent: model.RememberMe);

                TempData["SuccessMessage"] = $"Welcome back, {user.FirstName}!";

                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                {
                    return Redirect(model.ReturnUrl);
                }

                var roles = await _userManager.GetRolesAsync(user);
                if (roles.Contains("Admin"))
                {
                    return RedirectToAction("Index", "Admin");
                }

                return RedirectToAction("Dashboard", "User");
            }
        }

        // POST: /Account/ResendOtp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendOtp(string email, string purpose = "Login")
        {
            return await SendOtp(email, purpose);
        }

        // POST/GET: /Account/Logout
        [HttpPost]
        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            TempData["InfoMessage"] = "You have been logged out safely.";
            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/AccessDenied
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private static string GenerateSecureOtp()
        {
            return RandomNumberGenerator.GetInt32(100000, 1000000).ToString("D6");
        }
    }
}
