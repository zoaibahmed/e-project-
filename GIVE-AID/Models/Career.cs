using System;
using System.ComponentModel.DataAnnotations;

namespace GiveAid.Models
{
    public class Career
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Department { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Location { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Type { get; set; } = "Full-time"; // Full-time, Part-time, Volunteer, Internship

        [Required]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Requirements { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime PostedDate { get; set; } = DateTime.UtcNow;
    }
}
