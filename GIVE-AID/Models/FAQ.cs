using System;
using System.ComponentModel.DataAnnotations;

namespace GiveAid.Models
{
    public class FAQ
    {
        public int Id { get; set; }

        [Required]
        [StringLength(250)]
        public string Question { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Answer { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Category { get; set; } = "General"; // General, Donation, Programmes, NGO, User Account

        [Display(Name = "Display Order")]
        public int DisplayOrder { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
