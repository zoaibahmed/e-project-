using System;
using System.ComponentModel.DataAnnotations;

namespace GiveAid.Models
{
    public class Supporter
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(255)]
        public string? LogoPath { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [StringLength(50)]
        [Display(Name = "Contribution Type")]
        public string ContributionType { get; set; } = "Financial"; // Financial, Technical, In-Kind, Strategic

        public int DisplayOrder { get; set; } = 0;

        public bool IsActive { get; set; } = true;
    }
}
