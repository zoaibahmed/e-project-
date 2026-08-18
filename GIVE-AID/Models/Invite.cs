using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GiveAid.Models
{
    public class Invite
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Friend's Name")]
        public string FriendName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        [Display(Name = "Friend's Email")]
        public string FriendEmail { get; set; } = string.Empty;

        [StringLength(1000)]
        [Display(Name = "Personal Message")]
        public string? PersonalMessage { get; set; }

        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        [StringLength(20)]
        public string Status { get; set; } = "Sent";
    }
}
