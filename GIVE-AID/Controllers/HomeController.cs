using GiveAid.Data;
using GiveAid.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace GiveAid.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Home/Index
        public async Task<IActionResult> Index()
        {
            ViewBag.TotalDonationsAmount = await _context.Donations
                .Where(d => d.Status == "Successful")
                .SumAsync(d => (decimal?)d.Amount) ?? 0m;

            ViewBag.TotalDonationsCount = await _context.Donations
                .CountAsync(d => d.Status == "Successful");

            ViewBag.ActiveProgrammesCount = await _context.Programmes
                .CountAsync(p => p.IsActive);

            ViewBag.PartnerCount = await _context.Partners
                .CountAsync(p => p.IsActive);

            // Estimated people helped formula
            ViewBag.PeopleHelped = Math.Max(1250, (int)(ViewBag.TotalDonationsCount * 45 + ViewBag.ActiveProgrammesCount * 250));

            var featuredCauses = (await _context.Causes
                .Where(c => c.IsActive)
                .ToListAsync())
                .OrderByDescending(c => c.AmountRaised)
                .Take(6)
                .ToList();

            var featuredProgrammes = await _context.Programmes
                .Include(p => p.NGO)
                .Include(p => p.Registrations)
                .Where(p => p.IsActive)
                .OrderBy(p => p.StartDate)
                .Take(3)
                .ToListAsync();

            var partners = await _context.Partners
                .Where(p => p.IsActive)
                .OrderBy(p => p.DisplayOrder)
                .Take(6)
                .ToListAsync();

            var galleryImages = await _context.GalleryImages
                .OrderBy(g => g.DisplayOrder)
                .Take(6)
                .ToListAsync();

            ViewBag.FeaturedCauses = featuredCauses;
            ViewBag.FeaturedProgrammes = featuredProgrammes;
            ViewBag.Partners = partners;
            ViewBag.GalleryImages = galleryImages;

            return View();
        }

        // GET: /Home/About
        public async Task<IActionResult> About()
        {
            var aboutSections = await _context.AboutSections.ToDictionaryAsync(s => s.SectionKey);
            var teamMembers = await _context.TeamMembers
                .Where(t => t.IsActive)
                .OrderBy(t => t.DisplayOrder)
                .ToListAsync();

            var supporters = await _context.Supporters
                .Where(s => s.IsActive)
                .OrderBy(s => s.DisplayOrder)
                .ToListAsync();

            var careers = await _context.Careers
                .Where(c => c.IsActive)
                .OrderByDescending(c => c.PostedDate)
                .ToListAsync();

            ViewBag.AboutSections = aboutSections;
            ViewBag.TeamMembers = teamMembers;
            ViewBag.Supporters = supporters;
            ViewBag.Careers = careers;

            return View();
        }

        // GET: /Home/Partners
        public async Task<IActionResult> Partners()
        {
            var partners = await _context.Partners
                .Where(p => p.IsActive)
                .OrderBy(p => p.DisplayOrder)
                .ToListAsync();

            return View(partners);
        }

        // GET: /Home/NGOs
        public async Task<IActionResult> NGOs()
        {
            var ngos = await _context.NGOs
                .Include(n => n.Programmes)
                .Where(n => n.IsActive)
                .OrderBy(n => n.Name)
                .ToListAsync();

            return View(ngos);
        }

        // GET: /Home/NGODetails/5
        public async Task<IActionResult> NGODetails(int id)
        {
            var ngo = await _context.NGOs
                .Include(n => n.Programmes.Where(p => p.IsActive))
                .FirstOrDefaultAsync(n => n.Id == id && n.IsActive);

            if (ngo == null)
            {
                return NotFound();
            }

            return View(ngo);
        }

        // GET: /Home/Gallery
        public async Task<IActionResult> Gallery(string? category)
        {
            var query = _context.GalleryImages
                .Include(g => g.Programme)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(category) && category != "All")
            {
                query = query.Where(g => g.Category == category);
            }

            var images = await query
                .OrderBy(g => g.DisplayOrder)
                .ToListAsync();

            ViewBag.SelectedCategory = category ?? "All";
            ViewBag.Categories = await _context.GalleryImages
                .Select(g => g.Category)
                .Distinct()
                .ToListAsync();

            return View(images);
        }

        // GET: /Home/Contact
        [HttpGet]
        public IActionResult Contact()
        {
            return View();
        }

        // POST: /Home/Contact
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact(ContactMessage contactMessage)
        {
            if (ModelState.IsValid)
            {
                contactMessage.SubmittedAt = DateTime.UtcNow;
                contactMessage.IsRead = false;

                _context.ContactMessages.Add(contactMessage);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Thank you for getting in touch! Our team will respond shortly.";
                return RedirectToAction(nameof(Contact));
            }

            return View(contactMessage);
        }

        // GET: /Home/HelpCentre
        public async Task<IActionResult> HelpCentre(string? category, string? search)
        {
            var query = _context.FAQs
                .Where(f => f.IsActive)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(category) && category != "All")
            {
                query = query.Where(f => f.Category == category);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(f => f.Question.Contains(search) || f.Answer.Contains(search));
            }

            var faqs = await query
                .OrderBy(f => f.DisplayOrder)
                .ToListAsync();

            ViewBag.SelectedCategory = category ?? "All";
            ViewBag.SearchTerm = search ?? "";
            ViewBag.Categories = await _context.FAQs
                .Where(f => f.IsActive)
                .Select(f => f.Category)
                .Distinct()
                .ToListAsync();

            return View(faqs);
        }

        // GET: /Home/Privacy
        public IActionResult Privacy()
        {
            return View();
        }

        // Response for 404 / Error
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(int? code)
        {
            ViewBag.ErrorCode = code ?? 500;
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
