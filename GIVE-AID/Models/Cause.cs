using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GiveAid.Models
{
    public class Cause
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Cause Title")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Category { get; set; } = string.Empty; // Children, Education, Disabled Persons, Women, Youth, Elderly, Healthcare, Emergency Relief

        [Required]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(255)]
        [Display(Name = "Cover Image")]
        public string? ImagePath { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Range(1, 100000000)]
        [Display(Name = "Goal Amount ($)")]
        public decimal GoalAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Amount Raised ($)")]
        public decimal AmountRaised { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [NotMapped]
        public decimal RemainingAmount => Math.Max(0, GoalAmount - AmountRaised);

        [NotMapped]
        public double ProgressPercentage => GoalAmount > 0 ? Math.Min(100.0, (double)(AmountRaised / GoalAmount * 100)) : 0;

        // Navigation
        public virtual ICollection<Donation> Donations { get; set; } = new List<Donation>();
    }
}
