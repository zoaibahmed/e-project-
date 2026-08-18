using System.ComponentModel.DataAnnotations;

namespace GiveAid.ViewModels
{
    public class QueryViewModel
    {
        [Required(ErrorMessage = "Subject is required")]
        [StringLength(150)]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a category")]
        [StringLength(50)]
        public string Category { get; set; } = "General"; // Donation, Programme, Account, NGO, General, Other

        [Required(ErrorMessage = "Message is required")]
        [StringLength(3000, ErrorMessage = "Message cannot exceed 3000 characters")]
        public string Message { get; set; } = string.Empty;
    }

    public class InviteFriendViewModel
    {
        [Required(ErrorMessage = "Friend's name is required")]
        [StringLength(100)]
        [Display(Name = "Friend's Name")]
        public string FriendName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Friend's email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address format")]
        [Display(Name = "Friend's Email Address")]
        public string FriendEmail { get; set; } = string.Empty;

        [StringLength(1000)]
        [Display(Name = "Personal Note (Optional)")]
        public string? PersonalMessage { get; set; }
    }
}
