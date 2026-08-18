using GiveAid.Data;
using GiveAid.Models;
using GiveAid.Services;
using GiveAid.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace GiveAid.Controllers
{
    [Authorize]
    public class UserController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;

        public UserController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IEmailService emailService)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
        }

        // GET: /User/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var donations = await _context.Donations
                .Include(d => d.Cause)
                .Where(d => d.UserId == user.Id)
                .OrderByDescending(d => d.DonatedAt)
                .ToListAsync();

            var registrations = await _context.ProgrammeRegistrations
                .Include(r => r.Programme)
                .ThenInclude(p => p!.NGO)
                .Where(r => r.UserId == user.Id && r.Status != "Cancelled")
                .OrderByDescending(r => r.RegisteredAt)
                .ToListAsync();

            var queries = await _context.Queries
                .Include(q => q.Replies)
                .Where(q => q.UserId == user.Id)
                .OrderByDescending(q => q.CreatedAt)
                .ToListAsync();

            ViewBag.TotalDonated = donations.Where(d => d.Status == "Successful").Sum(d => d.Amount);
            ViewBag.DonationCount = donations.Count(d => d.Status == "Successful");
            ViewBag.ProgrammeCount = registrations.Count;
            ViewBag.OpenQueriesCount = queries.Count(q => q.Status == "Open" || q.Status == "In Progress");

            ViewBag.RecentDonations = donations.Take(5).ToList();
            ViewBag.UpcomingProgrammes = registrations.Take(5).ToList();
            ViewBag.RecentQueries = queries.Take(5).ToList();

            return View(user);
        }

        // GET: /User/Profile
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var roles = await _userManager.GetRolesAsync(user);

            var model = new UserProfileViewModel
            {
                UserId = user.Id,
                Email = user.Email!,
                Role = roles.FirstOrDefault() ?? "User",
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Phone = user.PhoneNumber,
                DateOfBirth = user.DateOfBirth,
                Gender = user.Gender,
                Address = user.Address,
                City = user.City,
                Occupation = user.Occupation,
                Organization = user.Organization,
                Qualification = user.Qualification
            };

            return View(model);
        }

        // POST: /User/Profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(UserProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                model.UserId = user.Id;
                model.Email = user.Email!;
                model.IsActive = user.IsActive;
                model.CreatedAt = user.CreatedAt;
                return View(model);
            }

            user.FirstName = model.FirstName;
            user.LastName = model.LastName;
            user.PhoneNumber = model.Phone;
            user.DateOfBirth = model.DateOfBirth;
            user.Gender = model.Gender;
            user.Address = model.Address;
            user.City = model.City;
            user.Occupation = model.Occupation;
            user.Organization = model.Organization;
            user.Qualification = model.Qualification;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Your profile information has been updated successfully.";
                return RedirectToAction(nameof(Profile));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // POST: /User/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Password change failed. Please check the inputs.";
                return RedirectToAction(nameof(Profile));
            }

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Your password has been changed successfully!";
                return RedirectToAction(nameof(Profile));
            }

            foreach (var error in result.Errors)
            {
                TempData["ErrorMessage"] = error.Description;
            }

            return RedirectToAction(nameof(Profile));
        }

        // GET: /User/MyDonations
        public async Task<IActionResult> MyDonations()
        {
            var userId = _userManager.GetUserId(User);
            var donations = await _context.Donations
                .Include(d => d.Cause)
                .Where(d => d.UserId == userId)
                .OrderByDescending(d => d.DonatedAt)
                .ToListAsync();

            return View(donations);
        }

        // GET: /User/MyProgrammes
        public async Task<IActionResult> MyProgrammes()
        {
            var userId = _userManager.GetUserId(User);
            var registrations = await _context.ProgrammeRegistrations
                .Include(r => r.Programme)
                .ThenInclude(p => p!.NGO)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RegisteredAt)
                .ToListAsync();

            return View(registrations);
        }

        // POST: /User/CancelProgrammeRegistration
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelProgrammeRegistration(int registrationId)
        {
            var userId = _userManager.GetUserId(User);
            var registration = await _context.ProgrammeRegistrations
                .FirstOrDefaultAsync(r => r.Id == registrationId && r.UserId == userId);

            if (registration == null)
            {
                return NotFound();
            }

            registration.Status = "Cancelled";
            _context.ProgrammeRegistrations.Update(registration);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Your programme registration has been cancelled.";
            return RedirectToAction(nameof(MyProgrammes));
        }

        // GET: /User/MyQueries
        public async Task<IActionResult> MyQueries()
        {
            var userId = _userManager.GetUserId(User);
            var queries = await _context.Queries
                .Include(q => q.Replies)
                .Where(q => q.UserId == userId)
                .OrderByDescending(q => q.CreatedAt)
                .ToListAsync();

            return View(queries);
        }

        // POST: /User/CreateQuery
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateQuery(QueryViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                var query = new Query
                {
                    UserId = user.Id,
                    Subject = model.Subject,
                    Category = model.Category,
                    Message = model.Message,
                    Status = "Open",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.Queries.Add(query);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Your query has been submitted! Our support team will respond shortly.";
                return RedirectToAction(nameof(MyQueries));
            }

            TempData["ErrorMessage"] = "Failed to submit query. Please fill in all required fields.";
            return RedirectToAction(nameof(MyQueries));
        }

        // GET: /User/QueryDetails/5
        public async Task<IActionResult> QueryDetails(int id)
        {
            var userId = _userManager.GetUserId(User);
            var query = await _context.Queries
                .Include(q => q.Replies)
                .ThenInclude(r => r.AdminUser)
                .FirstOrDefaultAsync(q => q.Id == id);

            if (query == null)
            {
                return NotFound();
            }

            // Security Check: User can only view their own query unless Admin
            if (query.UserId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return View(query);
        }

        // GET: /User/Invite
        [HttpGet]
        public IActionResult Invite()
        {
            return View(new InviteFriendViewModel());
        }

        // POST: /User/Invite
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Invite(InviteFriendViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                var invite = new Invite
                {
                    UserId = user.Id,
                    FriendName = model.FriendName,
                    FriendEmail = model.FriendEmail,
                    PersonalMessage = model.PersonalMessage,
                    SentAt = DateTime.UtcNow,
                    Status = "Sent"
                };

                _context.Invites.Add(invite);
                await _context.SaveChangesAsync();

                // Send email template safely with fallback
                await _emailService.SendFriendInvitationEmailAsync(model.FriendEmail, model.FriendName, user.FullName, model.PersonalMessage ?? "");

                TempData["SuccessMessage"] = $"An invitation to join Give-AID has been sent to {model.FriendName} ({model.FriendEmail})!";
                return RedirectToAction(nameof(Invite));
            }

            return View(model);
        }
    }
}
