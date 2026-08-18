using System;
using System.ComponentModel.DataAnnotations;

namespace GiveAid.Models
{
    public class ContactMessage
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [StringLength(30)]
        public string? Phone { get; set; }

        [Required]
        [StringLength(150)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Message { get; set; } = string.Empty;

        public bool IsRead { get; set; } = false;

        public DateTime? RepliedAt { get; set; }

        [StringLength(1000)]
        public string? AdminNotes { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    }
}
