using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace GiveAid.Models
{
    public class NGO
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "NGO Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(255)]
        [Display(Name = "Logo Image")]
        public string? LogoPath { get; set; }

        [Required]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Mission { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [StringLength(30)]
        public string Phone { get; set; } = string.Empty;

        [Url]
        [StringLength(255)]
        public string? Website { get; set; }

        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [StringLength(100)]
        public string City { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public virtual ICollection<Programme> Programmes { get; set; } = new List<Programme>();
    }
}
