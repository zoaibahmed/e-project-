using GiveAid.Data;
using GiveAid.Models;
using GiveAid.Services;
using GiveAid.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GiveAid.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly IFileUploadService _fileUploadService;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IEmailService emailService,
            IFileUploadService fileUploadService)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
            _fileUploadService = fileUploadService;
        }

        // GET: /Admin/Index (Dashboard)
        public async Task<IActionResult> Index()
        {
            var totalUsers = await _context.Users.CountAsync();
            var totalNGOs = await _context.NGOs.CountAsync();
            var totalPartners = await _context.Partners.CountAsync();
            var totalCauses = await _context.Causes.CountAsync();
            var totalDonationsCount = await _context.Donations.CountAsync(d => d.Status == "Successful");
            var totalDonationsAmount = await _context.Donations.Where(d => d.Status == "Successful").SumAsync(d => (decimal?)d.Amount) ?? 0m;
            var totalProgrammes = await _context.Programmes.CountAsync();
            var openQueriesCount = await _context.Queries.CountAsync(q => q.Status == "Open" || q.Status == "In Progress");

            var recentDonations = await _context.Donations
                .Include(d => d.Cause)
                .OrderByDescending(d => d.DonatedAt)
                .Take(5)
                .ToListAsync();

            var recentQueries = await _context.Queries
                .Include(q => q.User)
                .OrderByDescending(q => q.CreatedAt)
                .Take(5)
                .ToListAsync();

            var recentRegistrations = await _context.ProgrammeRegistrations
                .Include(r => r.User)
                .Include(r => r.Programme)
                .OrderByDescending(r => r.RegisteredAt)
                .Take(5)
                .ToListAsync();

            // Chart Data: Donations by Month
            var donations = await _context.Donations
                .Where(d => d.Status == "Successful")
                .ToListAsync();

            var donationsByMonth = donations
                .GroupBy(d => d.DonatedAt.ToString("MMM yyyy"))
                .ToDictionary(g => g.Key, g => g.Sum(d => d.Amount));

            // Chart Data: Donations by Cause Category
            var donationsByCause = await _context.Donations
                .Include(d => d.Cause)
                .Where(d => d.Status == "Successful" && d.Cause != null)
                .GroupBy(d => d.Cause!.Category)
                .Select(g => new { Category = g.Key, Total = g.Sum(d => d.Amount) })
                .ToDictionaryAsync(x => x.Category, x => x.Total);

            // Chart Data: User Registrations by Month
            var users = await _context.Users.ToListAsync();
            var userRegistrationsByMonth = users
                .GroupBy(u => u.CreatedAt.ToString("MMM yyyy"))
                .ToDictionary(g => g.Key, g => g.Count());

            var viewModel = new AdminDashboardViewModel
            {
                TotalUsers = totalUsers,
                TotalNGOs = totalNGOs,
                TotalPartners = totalPartners,
                TotalCauses = totalCauses,
                TotalDonationsCount = totalDonationsCount,
                TotalDonationsAmount = totalDonationsAmount,
                TotalProgrammes = totalProgrammes,
                OpenQueriesCount = openQueriesCount,
                RecentDonations = recentDonations,
                RecentQueries = recentQueries,
                RecentRegistrations = recentRegistrations,
                DonationsByMonth = donationsByMonth,
                DonationsByCause = donationsByCause,
                UserRegistrationsByMonth = userRegistrationsByMonth
            };

            return View(viewModel);
        }

        // ==================== USER MANAGEMENT ====================
        public async Task<IActionResult> Users(string? search, bool? activeOnly)
        {
            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(u => u.FirstName.Contains(search) || u.LastName.Contains(search) || u.Email!.Contains(search) || u.PhoneNumber!.Contains(search));
            }

            if (activeOnly.HasValue && activeOnly.Value)
            {
                query = query.Where(u => u.IsActive);
            }

            var users = await query.OrderByDescending(u => u.CreatedAt).ToListAsync();
            ViewBag.SearchTerm = search ?? "";
            return View(users);
        }

        public async Task<IActionResult> UserDetails(string id)
        {
            var user = await _context.Users
                .Include(u => u.Donations)
                .ThenInclude(d => d.Cause)
                .Include(u => u.ProgrammeRegistrations)
                .ThenInclude(pr => pr.Programme)
                .Include(u => u.Queries)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserStatus(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            user.IsActive = !user.IsActive;
            await _userManager.UpdateAsync(user);

            TempData["SuccessMessage"] = $"User status for '{user.FullName}' updated.";
            return RedirectToAction(nameof(Users));
        }

        // ==================== NGO MANAGEMENT ====================
        public async Task<IActionResult> NGOs()
        {
            var ngos = await _context.NGOs.Include(n => n.Programmes).OrderBy(n => n.Name).ToListAsync();
            return View(ngos);
        }

        [HttpGet]
        public IActionResult CreateNGO() => View(new NGO());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateNGO(NGO ngo, IFormFile? logoFile)
        {
            if (ModelState.IsValid)
            {
                if (logoFile != null)
                {
                    ngo.LogoPath = await _fileUploadService.UploadFileAsync(logoFile, "ngos");
                }
                ngo.CreatedAt = DateTime.UtcNow;
                _context.NGOs.Add(ngo);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "NGO created successfully!";
                return RedirectToAction(nameof(NGOs));
            }
            return View(ngo);
        }

        [HttpGet]
        public async Task<IActionResult> EditNGO(int id)
        {
            var ngo = await _context.NGOs.FindAsync(id);
            if (ngo == null) return NotFound();
            return View(ngo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditNGO(NGO ngo, IFormFile? logoFile)
        {
            if (ModelState.IsValid)
            {
                if (logoFile != null)
                {
                    _fileUploadService.DeleteFile(ngo.LogoPath);
                    ngo.LogoPath = await _fileUploadService.UploadFileAsync(logoFile, "ngos");
                }
                _context.NGOs.Update(ngo);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "NGO updated successfully!";
                return RedirectToAction(nameof(NGOs));
            }
            return View(ngo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteNGO(int id)
        {
            var ngo = await _context.NGOs.FindAsync(id);
            if (ngo == null) return NotFound();

            _fileUploadService.DeleteFile(ngo.LogoPath);
            _context.NGOs.Remove(ngo);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "NGO deleted successfully!";
            return RedirectToAction(nameof(NGOs));
        }

        // ==================== PARTNER MANAGEMENT ====================
        public async Task<IActionResult> Partners()
        {
            var partners = await _context.Partners.OrderBy(p => p.DisplayOrder).ToListAsync();
            return View(partners);
        }

        [HttpGet]
        public IActionResult CreatePartner() => View(new Partner());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePartner(Partner partner, IFormFile? logoFile)
        {
            if (ModelState.IsValid)
            {
                if (logoFile != null)
                {
                    partner.LogoPath = await _fileUploadService.UploadFileAsync(logoFile, "partners");
                }
                partner.CreatedAt = DateTime.UtcNow;
                _context.Partners.Add(partner);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Partner created successfully!";
                return RedirectToAction(nameof(Partners));
            }
            return View(partner);
        }

        [HttpGet]
        public async Task<IActionResult> EditPartner(int id)
        {
            var partner = await _context.Partners.FindAsync(id);
            if (partner == null) return NotFound();
            return View(partner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPartner(Partner partner, IFormFile? logoFile)
        {
            if (ModelState.IsValid)
            {
                if (logoFile != null)
                {
                    _fileUploadService.DeleteFile(partner.LogoPath);
                    partner.LogoPath = await _fileUploadService.UploadFileAsync(logoFile, "partners");
                }
                _context.Partners.Update(partner);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Partner updated successfully!";
                return RedirectToAction(nameof(Partners));
            }
            return View(partner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePartner(int id)
        {
            var partner = await _context.Partners.FindAsync(id);
            if (partner == null) return NotFound();

            _fileUploadService.DeleteFile(partner.LogoPath);
            _context.Partners.Remove(partner);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Partner deleted successfully!";
            return RedirectToAction(nameof(Partners));
        }

        // ==================== CAUSE MANAGEMENT ====================
        public async Task<IActionResult> Causes()
        {
            var causes = await _context.Causes.Include(c => c.Donations).OrderByDescending(c => c.CreatedAt).ToListAsync();
            return View(causes);
        }

        [HttpGet]
        public IActionResult CreateCause()
        {
            ViewBag.Categories = new[] { "Children", "Education", "Disabled Persons", "Women", "Youth", "Elderly", "Healthcare", "Emergency Relief" };
            return View(new Cause());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCause(Cause cause, IFormFile? imageFile)
        {
            if (ModelState.IsValid)
            {
                if (imageFile != null)
                {
                    cause.ImagePath = await _fileUploadService.UploadFileAsync(imageFile, "causes");
                }
                cause.CreatedAt = DateTime.UtcNow;
                _context.Causes.Add(cause);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Cause created successfully!";
                return RedirectToAction(nameof(Causes));
            }
            ViewBag.Categories = new[] { "Children", "Education", "Disabled Persons", "Women", "Youth", "Elderly", "Healthcare", "Emergency Relief" };
            return View(cause);
        }

        [HttpGet]
        public async Task<IActionResult> EditCause(int id)
        {
            var cause = await _context.Causes.FindAsync(id);
            if (cause == null) return NotFound();
            ViewBag.Categories = new[] { "Children", "Education", "Disabled Persons", "Women", "Youth", "Elderly", "Healthcare", "Emergency Relief" };
            return View(cause);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCause(Cause cause, IFormFile? imageFile)
        {
            if (ModelState.IsValid)
            {
                if (imageFile != null)
                {
                    _fileUploadService.DeleteFile(cause.ImagePath);
                    cause.ImagePath = await _fileUploadService.UploadFileAsync(imageFile, "causes");
                }
                _context.Causes.Update(cause);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Cause updated successfully!";
                return RedirectToAction(nameof(Causes));
            }
            ViewBag.Categories = new[] { "Children", "Education", "Disabled Persons", "Women", "Youth", "Elderly", "Healthcare", "Emergency Relief" };
            return View(cause);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCause(int id)
        {
            var cause = await _context.Causes.FindAsync(id);
            if (cause == null) return NotFound();

            _fileUploadService.DeleteFile(cause.ImagePath);
            _context.Causes.Remove(cause);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Cause deleted successfully!";
            return RedirectToAction(nameof(Causes));
        }

        // ==================== PROGRAMME MANAGEMENT ====================
        public async Task<IActionResult> Programmes()
        {
            var programmes = await _context.Programmes
                .Include(p => p.NGO)
                .Include(p => p.Registrations)
                .OrderByDescending(p => p.StartDate)
                .ToListAsync();

            return View(programmes);
        }

        [HttpGet]
        public async Task<IActionResult> CreateProgramme()
        {
            ViewBag.NGOs = await _context.NGOs.Where(n => n.IsActive).OrderBy(n => n.Name).ToListAsync();
            ViewBag.Categories = new[] { "Education", "Healthcare", "Children", "Women", "Youth", "Elderly", "Disabled", "Emergency Relief", "Community Development" };
            return View(new Programme { StartDate = DateTime.UtcNow.AddDays(7), EndDate = DateTime.UtcNow.AddDays(14) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProgramme(Programme programme, IFormFile? imageFile)
        {
            if (ModelState.IsValid)
            {
                if (imageFile != null)
                {
                    programme.ImagePath = await _fileUploadService.UploadFileAsync(imageFile, "programmes");
                }
                programme.CreatedAt = DateTime.UtcNow;
                _context.Programmes.Add(programme);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Programme created successfully!";
                return RedirectToAction(nameof(Programmes));
            }
            ViewBag.NGOs = await _context.NGOs.Where(n => n.IsActive).OrderBy(n => n.Name).ToListAsync();
            ViewBag.Categories = new[] { "Education", "Healthcare", "Children", "Women", "Youth", "Elderly", "Disabled", "Emergency Relief", "Community Development" };
            return View(programme);
        }

        [HttpGet]
        public async Task<IActionResult> EditProgramme(int id)
        {
            var programme = await _context.Programmes.FindAsync(id);
            if (programme == null) return NotFound();
            ViewBag.NGOs = await _context.NGOs.Where(n => n.IsActive).OrderBy(n => n.Name).ToListAsync();
            ViewBag.Categories = new[] { "Education", "Healthcare", "Children", "Women", "Youth", "Elderly", "Disabled", "Emergency Relief", "Community Development" };
            return View(programme);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProgramme(Programme programme, IFormFile? imageFile)
        {
            if (ModelState.IsValid)
            {
                if (imageFile != null)
                {
                    _fileUploadService.DeleteFile(programme.ImagePath);
                    programme.ImagePath = await _fileUploadService.UploadFileAsync(imageFile, "programmes");
                }
                _context.Programmes.Update(programme);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Programme updated successfully!";
                return RedirectToAction(nameof(Programmes));
            }
            ViewBag.NGOs = await _context.NGOs.Where(n => n.IsActive).OrderBy(n => n.Name).ToListAsync();
            ViewBag.Categories = new[] { "Education", "Healthcare", "Children", "Women", "Youth", "Elderly", "Disabled", "Emergency Relief", "Community Development" };
            return View(programme);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProgramme(int id)
        {
            var programme = await _context.Programmes.FindAsync(id);
            if (programme == null) return NotFound();

            _fileUploadService.DeleteFile(programme.ImagePath);
            _context.Programmes.Remove(programme);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Programme deleted successfully!";
            return RedirectToAction(nameof(Programmes));
        }

        public async Task<IActionResult> ProgrammeParticipants(int id)
        {
            var programme = await _context.Programmes
                .Include(p => p.NGO)
                .Include(p => p.Registrations)
                .ThenInclude(r => r.User)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (programme == null) return NotFound();
            return View(programme);
        }

        // ==================== GALLERY MANAGEMENT ====================
        public async Task<IActionResult> Gallery()
        {
            var images = await _context.GalleryImages
                .Include(g => g.Programme)
                .OrderBy(g => g.DisplayOrder)
                .ToListAsync();

            return View(images);
        }

        [HttpGet]
        public async Task<IActionResult> CreateGalleryImage()
        {
            ViewBag.Programmes = await _context.Programmes.Where(p => p.IsActive).ToListAsync();
            return View(new GalleryImage());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateGalleryImage(GalleryImage image, IFormFile? imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
            {
                ModelState.AddModelError("ImagePath", "Please select an image file to upload.");
            }

            if (ModelState.IsValid)
            {
                image.ImagePath = await _fileUploadService.UploadFileAsync(imageFile, "gallery") ?? "";
                image.CreatedAt = DateTime.UtcNow;
                _context.GalleryImages.Add(image);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Gallery image added successfully!";
                return RedirectToAction(nameof(Gallery));
            }

            ViewBag.Programmes = await _context.Programmes.Where(p => p.IsActive).ToListAsync();
            return View(image);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteGalleryImage(int id)
        {
            var image = await _context.GalleryImages.FindAsync(id);
            if (image == null) return NotFound();

            _fileUploadService.DeleteFile(image.ImagePath);
            _context.GalleryImages.Remove(image);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Gallery image deleted!";
            return RedirectToAction(nameof(Gallery));
        }

        // ==================== FAQ MANAGEMENT ====================
        public async Task<IActionResult> FAQs()
        {
            var faqs = await _context.FAQs.OrderBy(f => f.DisplayOrder).ToListAsync();
            return View(faqs);
        }

        [HttpGet]
        public IActionResult CreateFAQ() => View(new FAQ());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFAQ(FAQ faq)
        {
            if (ModelState.IsValid)
            {
                faq.CreatedAt = DateTime.UtcNow;
                _context.FAQs.Add(faq);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "FAQ created successfully!";
                return RedirectToAction(nameof(FAQs));
            }
            return View(faq);
        }

        [HttpGet]
        public async Task<IActionResult> EditFAQ(int id)
        {
            var faq = await _context.FAQs.FindAsync(id);
            if (faq == null) return NotFound();
            return View(faq);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditFAQ(FAQ faq)
        {
            if (ModelState.IsValid)
            {
                _context.FAQs.Update(faq);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "FAQ updated successfully!";
                return RedirectToAction(nameof(FAQs));
            }
            return View(faq);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFAQ(int id)
        {
            var faq = await _context.FAQs.FindAsync(id);
            if (faq == null) return NotFound();

            _context.FAQs.Remove(faq);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "FAQ deleted!";
            return RedirectToAction(nameof(FAQs));
        }

        // ==================== ABOUT & TEAM & SUPPORTERS MANAGEMENT ====================
        public async Task<IActionResult> About()
        {
            var sections = await _context.AboutSections.ToListAsync();
            var team = await _context.TeamMembers.OrderBy(t => t.DisplayOrder).ToListAsync();
            var supporters = await _context.Supporters.OrderBy(s => s.DisplayOrder).ToListAsync();
            var careers = await _context.Careers.OrderByDescending(c => c.PostedDate).ToListAsync();

            ViewBag.Sections = sections;
            ViewBag.Team = team;
            ViewBag.Supporters = supporters;
            ViewBag.Careers = careers;

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> EditAboutSection(int id)
        {
            var section = await _context.AboutSections.FindAsync(id);
            if (section == null) return NotFound();
            return View(section);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAboutSection(AboutSection section)
        {
            if (ModelState.IsValid)
            {
                section.UpdatedAt = DateTime.UtcNow;
                _context.AboutSections.Update(section);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"About section '{section.Title}' updated!";
                return RedirectToAction(nameof(About));
            }
            return View(section);
        }

        // Team Member CRUD
        [HttpGet]
        public IActionResult CreateTeamMember() => View(new TeamMember());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTeamMember(TeamMember member, IFormFile? photoFile)
        {
            if (ModelState.IsValid)
            {
                if (photoFile != null)
                {
                    member.PhotoPath = await _fileUploadService.UploadFileAsync(photoFile, "team");
                }
                _context.TeamMembers.Add(member);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Team member added!";
                return RedirectToAction(nameof(About));
            }
            return View(member);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTeamMember(int id)
        {
            var member = await _context.TeamMembers.FindAsync(id);
            if (member == null) return NotFound();
            _fileUploadService.DeleteFile(member.PhotoPath);
            _context.TeamMembers.Remove(member);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Team member removed!";
            return RedirectToAction(nameof(About));
        }

        // ==================== QUERY MANAGEMENT ====================
        public async Task<IActionResult> Queries(string? status)
        {
            var query = _context.Queries
                .Include(q => q.User)
                .Include(q => q.Replies)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                query = query.Where(q => q.Status == status);
            }

            var queries = await query.OrderByDescending(q => q.CreatedAt).ToListAsync();
            ViewBag.SelectedStatus = status ?? "All";
            return View(queries);
        }

        public async Task<IActionResult> QueryDetails(int id)
        {
            var query = await _context.Queries
                .Include(q => q.User)
                .Include(q => q.Replies)
                .ThenInclude(r => r.AdminUser)
                .FirstOrDefaultAsync(q => q.Id == id);

            if (query == null) return NotFound();
            return View(query);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReplyQuery(int queryId, string replyMessage, string newStatus)
        {
            var query = await _context.Queries
                .Include(q => q.User)
                .FirstOrDefaultAsync(q => q.Id == queryId);

            if (query == null) return NotFound();

            var adminUser = await _userManager.GetUserAsync(User);
            if (adminUser == null) return RedirectToAction("Login", "Account");

            if (!string.IsNullOrWhiteSpace(replyMessage))
            {
                var reply = new QueryReply
                {
                    QueryId = query.Id,
                    AdminUserId = adminUser.Id,
                    ReplyMessage = replyMessage,
                    RepliedAt = DateTime.UtcNow
                };

                _context.QueryReplies.Add(reply);
                query.Status = string.IsNullOrWhiteSpace(newStatus) ? "Replied" : newStatus;
                query.UpdatedAt = DateTime.UtcNow;

                _context.Queries.Update(query);
                await _context.SaveChangesAsync();

                // Send notification email to user
                if (query.User != null && !string.IsNullOrWhiteSpace(query.User.Email))
                {
                    await _emailService.SendQueryReplyEmailAsync(query.User.Email, query.User.FullName, query.Subject, replyMessage);
                }

                TempData["SuccessMessage"] = "Reply sent and query updated successfully!";
            }

            return RedirectToAction(nameof(QueryDetails), new { id = queryId });
        }

        // ==================== DONATION MANAGEMENT ====================
        public async Task<IActionResult> Donations(string? search, int? causeId, string? status)
        {
            var query = _context.Donations
                .Include(d => d.Cause)
                .Include(d => d.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(d => d.TransactionId.Contains(search) || d.DonorName.Contains(search) || d.DonorEmail.Contains(search));
            }

            if (causeId.HasValue && causeId.Value > 0)
            {
                query = query.Where(d => d.CauseId == causeId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                query = query.Where(d => d.Status == status);
            }

            var donations = await query.OrderByDescending(d => d.DonatedAt).ToListAsync();

            ViewBag.Causes = await _context.Causes.ToListAsync();
            ViewBag.SearchTerm = search ?? "";
            ViewBag.SelectedCause = causeId ?? 0;
            ViewBag.SelectedStatus = status ?? "All";

            return View(donations);
        }

        public async Task<IActionResult> DonationDetails(int id)
        {
            var donation = await _context.Donations
                .Include(d => d.Cause)
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (donation == null) return NotFound();
            return View(donation);
        }

        // ==================== CONTACT SUBMISSIONS ====================
        public async Task<IActionResult> ContactSubmissions()
        {
            var messages = await _context.ContactMessages
                .OrderByDescending(m => m.SubmittedAt)
                .ToListAsync();

            return View(messages);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkContactRead(int id)
        {
            var message = await _context.ContactMessages.FindAsync(id);
            if (message == null) return NotFound();

            message.IsRead = true;
            _context.ContactMessages.Update(message);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Message marked as read.";
            return RedirectToAction(nameof(ContactSubmissions));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteContact(int id)
        {
            var message = await _context.ContactMessages.FindAsync(id);
            if (message == null) return NotFound();

            _context.ContactMessages.Remove(message);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Message archived/deleted.";
            return RedirectToAction(nameof(ContactSubmissions));
        }

        // ==================== REPORTS & EXPORTS ====================
        public async Task<IActionResult> Reports()
        {
            var totalDonationsAmount = await _context.Donations.Where(d => d.Status == "Successful").SumAsync(d => (decimal?)d.Amount) ?? 0m;
            var totalDonationsCount = await _context.Donations.CountAsync(d => d.Status == "Successful");
            var totalUsers = await _context.Users.CountAsync();
            var totalProgrammeRegistrations = await _context.ProgrammeRegistrations.CountAsync(r => r.Status != "Cancelled");

            var donationsByCause = await _context.Donations
                .Include(d => d.Cause)
                .Where(d => d.Status == "Successful" && d.Cause != null)
                .GroupBy(d => new { d.Cause!.Name, d.Cause.Category })
                .Select(g => new DonationReportItem
                {
                    CauseName = g.Key.Name,
                    Category = g.Key.Category,
                    Count = g.Count(),
                    TotalAmount = g.Sum(d => d.Amount)
                })
                .OrderByDescending(r => r.TotalAmount)
                .ToListAsync();

            var programmeReports = await _context.Programmes
                .Include(p => p.NGO)
                .Include(p => p.Registrations)
                .Select(p => new ProgrammeReportItem
                {
                    ProgrammeTitle = p.Title,
                    Category = p.Category,
                    NGOName = p.NGO != null ? p.NGO.Name : "N/A",
                    RegistrationsCount = p.Registrations.Count(r => r.Status != "Cancelled"),
                    Capacity = p.MaxParticipants
                })
                .OrderByDescending(p => p.RegistrationsCount)
                .ToListAsync();

            var model = new ReportViewModel
            {
                TotalDonationsAmount = totalDonationsAmount,
                TotalDonationsCount = totalDonationsCount,
                TotalUsers = totalUsers,
                TotalProgrammeRegistrations = totalProgrammeRegistrations,
                DonationsByCause = donationsByCause,
                ProgrammeRegistrations = programmeReports
            };

            return View(model);
        }

        // CSV Export: Donations
        public async Task<IActionResult> ExportDonationsCsv()
        {
            var donations = await _context.Donations
                .Include(d => d.Cause)
                .OrderByDescending(d => d.DonatedAt)
                .ToListAsync();

            var builder = new StringBuilder();
            builder.AppendLine("Transaction ID,Donor Name,Donor Email,Donor Phone,Cause,Amount,Payment Method,Masked Card,Status,Date");

            foreach (var d in donations)
            {
                string causeTitle = d.Cause?.Name.Replace(",", " ") ?? "N/A";
                builder.AppendLine($"\"{d.TransactionId}\",\"{d.DonorName}\",\"{d.DonorEmail}\",\"{d.DonorPhone}\",\"{causeTitle}\",{d.Amount:F2},\"{d.PaymentMethod}\",\"{d.MaskedCardNumber}\",\"{d.Status}\",\"{d.DonatedAt:yyyy-MM-dd HH:mm}\"");
            }

            byte[] buffer = Encoding.UTF8.GetBytes(builder.ToString());
            return File(buffer, "text/csv", $"GiveAid_Donations_Report_{DateTime.UtcNow:yyyyMMdd}.csv");
        }

        // CSV Export: Users
        public async Task<IActionResult> ExportUsersCsv()
        {
            var users = await _context.Users.OrderByDescending(u => u.CreatedAt).ToListAsync();

            var builder = new StringBuilder();
            builder.AppendLine("User ID,First Name,Last Name,Email,Phone,Occupation,Organization,City,Status,Registered Date");

            foreach (var u in users)
            {
                builder.AppendLine($"\"{u.Id}\",\"{u.FirstName}\",\"{u.LastName}\",\"{u.Email}\",\"{u.PhoneNumber}\",\"{u.Occupation}\",\"{u.Organization}\",\"{u.City}\",\"{(u.IsActive ? "Active" : "Inactive")}\",\"{u.CreatedAt:yyyy-MM-dd}\"");
            }

            byte[] buffer = Encoding.UTF8.GetBytes(builder.ToString());
            return File(buffer, "text/csv", $"GiveAid_Users_Report_{DateTime.UtcNow:yyyyMMdd}.csv");
        }

        // GET: /Admin/Chat
        [HttpGet]
        public async Task<IActionResult> Chat(string? userId = null)
        {
            var adminUser = await _userManager.GetUserAsync(User);
            if (adminUser == null) return Challenge();

            // Fetch distinct users who have sent or received messages from admins
            var distinctUserIds = await _context.ChatMessages
                .Where(m => m.SenderId == adminUser.Id || m.ReceiverId == adminUser.Id)
                .Select(m => m.SenderId == adminUser.Id ? m.ReceiverId : m.SenderId)
                .Distinct()
                .ToListAsync();

            // If no threads yet, include regular registered users
            if (!distinctUserIds.Any())
            {
                distinctUserIds = await _context.Users
                    .Where(u => u.Id != adminUser.Id)
                    .Take(8)
                    .Select(u => u.Id)
                    .ToListAsync();
            }

            var userThreads = new List<GiveAid.ViewModels.AdminChatUserViewModel>();

            foreach (var uId in distinctUserIds)
            {
                var u = await _userManager.FindByIdAsync(uId);
                if (u == null) continue;

                var lastMsg = await _context.ChatMessages
                    .Where(m => (m.SenderId == adminUser.Id && m.ReceiverId == uId) ||
                                (m.SenderId == uId && m.ReceiverId == adminUser.Id))
                    .OrderByDescending(m => m.SentAt)
                    .FirstOrDefaultAsync();

                var unreadCount = await _context.ChatMessages
                    .Where(m => m.SenderId == uId && m.ReceiverId == adminUser.Id && !m.IsRead)
                    .CountAsync();

                userThreads.Add(new GiveAid.ViewModels.AdminChatUserViewModel
                {
                    UserId = u.Id,
                    UserName = u.FullName,
                    UserEmail = u.Email ?? "",
                    LastMessage = lastMsg?.Message ?? "No messages yet",
                    LastMessageTime = lastMsg?.SentAt.ToString("hh:mm tt") ?? "",
                    UnreadCount = unreadCount
                });
            }

            // Determine active selected user
            string activeUserId = userId ?? userThreads.FirstOrDefault()?.UserId ?? "";
            var activeUser = !string.IsNullOrEmpty(activeUserId) ? await _userManager.FindByIdAsync(activeUserId) : null;

            var activeConversation = new List<ChatMessage>();
            if (activeUser != null)
            {
                activeConversation = await _context.ChatMessages
                    .Where(m => (m.SenderId == adminUser.Id && m.ReceiverId == activeUserId) ||
                                (m.SenderId == activeUserId && m.ReceiverId == adminUser.Id))
                    .OrderBy(m => m.SentAt)
                    .Include(m => m.Sender)
                    .ToListAsync();

                // Mark unread as read
                var unread = activeConversation.Where(m => m.SenderId == activeUserId && !m.IsRead).ToList();
                if (unread.Any())
                {
                    unread.ForEach(m => m.IsRead = true);
                    await _context.SaveChangesAsync();
                }
            }

            ViewBag.ActiveUser = activeUser;
            ViewBag.ActiveUserId = activeUserId;
            ViewBag.AdminUser = adminUser;
            ViewBag.ActiveConversation = activeConversation;

            return View(userThreads);
        }
    }
}
