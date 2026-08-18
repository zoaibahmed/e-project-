using GiveAid.Data;
using GiveAid.Models;
using GiveAid.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace GiveAid.Controllers
{
    public class ProgrammesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;

        public ProgrammesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IEmailService emailService)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
        }

        // GET: /Programmes
        public async Task<IActionResult> Index(string? category, int? ngoId, string? search)
        {
            var query = _context.Programmes
                .Include(p => p.NGO)
                .Include(p => p.Registrations)
                .Where(p => p.IsActive)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(category) && category != "All")
            {
                query = query.Where(p => p.Category == category);
            }

            if (ngoId.HasValue && ngoId.Value > 0)
            {
                query = query.Where(p => p.NGOId == ngoId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p => p.Title.Contains(search) || p.Description.Contains(search) || p.Location.Contains(search));
            }

            var programmes = await query
                .OrderBy(p => p.StartDate)
                .ToListAsync();

            ViewBag.SelectedCategory = category ?? "All";
            ViewBag.SelectedNGO = ngoId ?? 0;
            ViewBag.SearchTerm = search ?? "";

            ViewBag.Categories = new[] { "Education", "Healthcare", "Children", "Women", "Youth", "Elderly", "Disabled", "Emergency Relief", "Community Development" };
            ViewBag.NGOs = await _context.NGOs.Where(n => n.IsActive).OrderBy(n => n.Name).ToListAsync();

            return View(programmes);
        }

        // GET: /Programmes/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var programme = await _context.Programmes
                .Include(p => p.NGO)
                .Include(p => p.Registrations)
                .Include(p => p.GalleryImages)
                .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

            if (programme == null)
            {
                return NotFound();
            }

            bool isRegistered = false;
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var userId = _userManager.GetUserId(User);
                isRegistered = programme.Registrations.Any(r => r.UserId == userId && r.Status != "Cancelled");
            }

            ViewBag.IsRegistered = isRegistered;
            return View(programme);
        }

        // POST: /Programmes/RegisterInterest
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> RegisterInterest(int programmeId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var programme = await _context.Programmes
                .Include(p => p.Registrations)
                .FirstOrDefaultAsync(p => p.Id == programmeId && p.IsActive);

            if (programme == null)
            {
                return NotFound();
            }

            var existingRegistration = await _context.ProgrammeRegistrations
                .FirstOrDefaultAsync(r => r.UserId == user.Id && r.ProgrammeId == programmeId);

            if (existingRegistration != null)
            {
                if (existingRegistration.Status == "Cancelled")
                {
                    existingRegistration.Status = "Registered";
                    existingRegistration.RegisteredAt = DateTime.UtcNow;
                    _context.ProgrammeRegistrations.Update(existingRegistration);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Your registration for '{programme.Title}' has been reactivated!";
                }
                else
                {
                    TempData["InfoMessage"] = $"You are already registered for '{programme.Title}'.";
                }
                return RedirectToAction(nameof(Details), new { id = programmeId });
            }

            int currentRegisteredCount = programme.Registrations.Count(r => r.Status != "Cancelled");
            if (currentRegisteredCount >= programme.MaxParticipants)
            {
                TempData["ErrorMessage"] = $"Sorry, '{programme.Title}' has reached maximum participant capacity.";
                return RedirectToAction(nameof(Details), new { id = programmeId });
            }

            var registration = new ProgrammeRegistration
            {
                UserId = user.Id,
                ProgrammeId = programmeId,
                RegisteredAt = DateTime.UtcNow,
                Status = "Registered"
            };

            _context.ProgrammeRegistrations.Add(registration);
            await _context.SaveChangesAsync();

            // Send Email Confirmation
            string dateLoc = $"{programme.StartDate:f} at {programme.Location}";
            await _emailService.SendProgrammeRegistrationEmailAsync(user.Email!, user.FullName, programme.Title, dateLoc);

            TempData["SuccessMessage"] = $"Successfully registered interest for '{programme.Title}'!";
            return RedirectToAction(nameof(Details), new { id = programmeId });
        }
    }
}
