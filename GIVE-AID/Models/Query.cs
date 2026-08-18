using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GiveAid.Models
{
    public class Query
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }

        [Required]
        [StringLength(150)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Category { get; set; } = "General"; // Donation, Programme, Account, NGO, General, Other

        [Required]
        [StringLength(3000)]
        public string Message { get; set; } = string.Empty;

        [StringLength(30)]
        public string Status { get; set; } = "Open"; // Open, In Progress, Replied, Closed

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public virtual ICollection<QueryReply> Replies { get; set; } = new List<QueryReply>();
    }
}
