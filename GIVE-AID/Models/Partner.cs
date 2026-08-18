using System;
using System.ComponentModel.DataAnnotations;

namespace GiveAid.Models
{
    public class Partner
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Partner Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(255)]
        [Display(Name = "Partner Logo")]
        public string? LogoPath { get; set; }

        [StringLength(1000)]
        public string? Description { get; set; }

        [Url]
        [StringLength(255)]
        [Display(Name = "Website URL")]
        public string? WebsiteUrl { get; set; }

        public bool IsActive { get; set; } = true;

        [Display(Name = "Display Order")]
        public int DisplayOrder { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
