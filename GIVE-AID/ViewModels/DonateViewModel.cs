using GiveAid.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace GiveAid.ViewModels
{
    public class DonateViewModel
    {
        public int? CauseId { get; set; }
        public Cause? Cause { get; set; }
        public List<Cause> AvailableCauses { get; set; } = new List<Cause>();

        [Required(ErrorMessage = "Please enter or select a donation amount")]
        [Range(1, 1000000, ErrorMessage = "Donation amount must be between $1 and $1,000,000")]
        [Display(Name = "Donation Amount ($)")]
        public decimal Amount { get; set; } = 50;

        [Required(ErrorMessage = "Donor name is required")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string DonorName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        [Display(Name = "Email Address")]
        public string DonorEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required")]
        [Phone]
        [Display(Name = "Phone Number")]
        public string DonorPhone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a payment method")]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; } = "Credit Card";

        [Required(ErrorMessage = "Card holder name is required")]
        [StringLength(100)]
        [Display(Name = "Card Holder Name")]
        public string CardHolderName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Card number is required")]
        [RegularExpression(@"^\d{4}[\s-]?\d{4}[\s-]?\d{4}[\s-]?\d{4}$", ErrorMessage = "Enter a valid 16-digit card number")]
        [Display(Name = "Card Number")]
        public string CardNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Expiry date is required")]
        [RegularExpression(@"^(0[1-9]|1[0-2])\/?([0-9]{2})$", ErrorMessage = "Expiry date must be in MM/YY format")]
        [Display(Name = "Expiry Date (MM/YY)")]
        public string ExpiryDate { get; set; } = string.Empty;

        [Required(ErrorMessage = "CVV code is required")]
        [RegularExpression(@"^\d{3,4}$", ErrorMessage = "CVV must be 3 or 4 digits")]
        [DataType(DataType.Password)]
        [Display(Name = "CVV")]
        public string CVV { get; set; } = string.Empty;
    }
}
