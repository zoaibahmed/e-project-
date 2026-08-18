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
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GiveAid.Controllers
{
    public class DonateController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;

        public DonateController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IEmailService emailService)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
        }

        // GET: /Donate
        public async Task<IActionResult> Index(int? causeId, decimal? amount)
        {
            var causes = await _context.Causes
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            var viewModel = new DonateViewModel
            {
                CauseId = causeId,
                Amount = amount ?? 50m,
                AvailableCauses = causes
            };

            if (causeId.HasValue)
            {
                viewModel.Cause = causes.FirstOrDefault(c => c.Id == causeId.Value);
            }

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    viewModel.DonorName = user.FullName;
                    viewModel.DonorEmail = user.Email ?? "";
                    viewModel.DonorPhone = user.PhoneNumber ?? "";
                    viewModel.CardHolderName = user.FullName;
                }
            }

            return View(viewModel);
        }

        // POST: /Donate/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(DonateViewModel model)
        {
            // Per requirement #9: If user is not logged in, ask them to register/login before completing donation
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                TempData["InfoMessage"] = "Please login or register an account before completing your donation.";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Donate", new { causeId = model.CauseId, amount = model.Amount }) });
            }

            model.AvailableCauses = await _context.Causes.Where(c => c.IsActive).ToListAsync();

            if (!model.CauseId.HasValue || model.CauseId.Value == 0)
            {
                ModelState.AddModelError("CauseId", "Please select a cause to support.");
                return View("Index", model);
            }

            model.Cause = await _context.Causes.FirstOrDefaultAsync(c => c.Id == model.CauseId.Value);
            if (model.Cause == null)
            {
                ModelState.AddModelError("CauseId", "Selected cause is invalid or inactive.");
                return View("Index", model);
            }

            return View("Checkout", model);
        }

        // POST: /Donate/ProcessDonation
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> ProcessDonation(DonateViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            model.AvailableCauses = await _context.Causes.Where(c => c.IsActive).ToListAsync();

            if (!model.CauseId.HasValue)
            {
                ModelState.AddModelError("CauseId", "Please select a cause.");
                return View("Checkout", model);
            }

            var cause = await _context.Causes.FirstOrDefaultAsync(c => c.Id == model.CauseId.Value);
            if (cause == null)
            {
                ModelState.AddModelError("CauseId", "Selected cause not found.");
                return View("Checkout", model);
            }
            model.Cause = cause;

            // Validate Card Number Format (16 digits)
            string cleanCard = Regex.Replace(model.CardNumber ?? "", @"\D", "");
            if (cleanCard.Length != 16)
            {
                ModelState.AddModelError("CardNumber", "Card number must contain exactly 16 digits.");
            }

            // Validate Expiry Date MM/YY format & future date
            if (!string.IsNullOrWhiteSpace(model.ExpiryDate))
            {
                var parts = model.ExpiryDate.Split('/');
                if (parts.Length == 2 && int.TryParse(parts[0], out int month) && int.TryParse(parts[1], out int year))
                {
                    int fullYear = 2000 + year;
                    var expiryDateTime = new DateTime(fullYear, month, DateTime.DaysInMonth(fullYear, month), 23, 59, 59);
                    if (expiryDateTime < DateTime.UtcNow)
                    {
                        ModelState.AddModelError("ExpiryDate", "Card has expired.");
                    }
                }
                else
                {
                    ModelState.AddModelError("ExpiryDate", "Invalid expiry date format. Use MM/YY.");
                }
            }

            // Validate CVV
            string cleanCVV = Regex.Replace(model.CVV ?? "", @"\D", "");
            if (cleanCVV.Length < 3 || cleanCVV.Length > 4)
            {
                ModelState.AddModelError("CVV", "CVV must be 3 or 4 digits.");
            }

            if (!ModelState.IsValid)
            {
                return View("Checkout", model);
            }

            // Generate Masked Card & Transaction ID
            string lastFour = cleanCard.Substring(12, 4);
            string maskedCard = $"************{lastFour}";
            
            // Format Transaction ID: DON-YYYYMMDD-XXXX
            int donationCountToday = await _context.Donations.CountAsync(d => d.DonatedAt.Date == DateTime.UtcNow.Date) + 1;
            string transactionId = $"DON-{DateTime.UtcNow:yyyyMMdd}-{donationCountToday:D4}";

            // Create Donation Record
            var donation = new Donation
            {
                UserId = user.Id,
                CauseId = cause.Id,
                Amount = model.Amount,
                PaymentMethod = model.PaymentMethod,
                CardHolderName = model.CardHolderName,
                MaskedCardNumber = maskedCard,
                LastFourDigits = lastFour,
                TransactionId = transactionId,
                Status = "Successful",
                DonorName = string.IsNullOrWhiteSpace(model.DonorName) ? user.FullName : model.DonorName,
                DonorEmail = string.IsNullOrWhiteSpace(model.DonorEmail) ? user.Email! : model.DonorEmail,
                DonorPhone = string.IsNullOrWhiteSpace(model.DonorPhone) ? user.PhoneNumber ?? "" : model.DonorPhone,
                DonatedAt = DateTime.UtcNow
            };

            _context.Donations.Add(donation);

            // Update Cause's Amount Raised!
            cause.AmountRaised += model.Amount;
            _context.Causes.Update(cause);

            await _context.SaveChangesAsync();

            // Send Email Receipt
            await _emailService.SendDonationReceiptAsync(donation.DonorEmail, donation.DonorName, donation.TransactionId, donation.Amount, cause.Name);

            TempData["SuccessMessage"] = $"Thank you! Your donation of ${model.Amount:N2} was successful.";
            return RedirectToAction(nameof(Receipt), new { transactionId = donation.TransactionId });
        }

        // GET: /Donate/Receipt?transactionId=DON-20260814-0001
        public async Task<IActionResult> Receipt(string transactionId)
        {
            if (string.IsNullOrWhiteSpace(transactionId))
            {
                return NotFound();
            }

            var donation = await _context.Donations
                .Include(d => d.Cause)
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.TransactionId == transactionId);

            if (donation == null)
            {
                return NotFound();
            }

            // Security Check: User can only view their own donation receipt unless Admin
            if (donation.UserId != null && User.Identity != null && User.Identity.IsAuthenticated)
            {
                var currentUserId = _userManager.GetUserId(User);
                if (donation.UserId != currentUserId && !User.IsInRole("Admin"))
                {
                    return Forbid();
                }
            }

            return View(donation);
        }
    }
}
