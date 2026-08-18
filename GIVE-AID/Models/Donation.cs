using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GiveAid.Models
{
    public class Donation
    {
        public int Id { get; set; }

        public string? UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }

        [Required]
        public int CauseId { get; set; }

        [ForeignKey("CauseId")]
        public virtual Cause? Cause { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Range(1, 1000000)]
        [Display(Name = "Donation Amount ($)")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; } = "Credit Card";

        [Required]
        [StringLength(100)]
        [Display(Name = "Card Holder Name")]
        public string CardHolderName { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        [Display(Name = "Masked Card Number")]
        public string MaskedCardNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(4)]
        public string LastFourDigits { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        [Display(Name = "Transaction ID")]
        public string TransactionId { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Successful";

        [Required]
        [StringLength(100)]
        [Display(Name = "Donor Name")]
        public string DonorName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        [Display(Name = "Donor Email")]
        public string DonorEmail { get; set; } = string.Empty;

        [Phone]
        [StringLength(30)]
        [Display(Name = "Donor Phone")]
        public string DonorPhone { get; set; } = string.Empty;

        public DateTime DonatedAt { get; set; } = DateTime.UtcNow;
    }
}
