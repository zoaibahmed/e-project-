using System.ComponentModel.DataAnnotations;

namespace GiveAid.ViewModels
{
    public class VerifyOtpViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter the 6-digit verification code")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "Verification code must be exactly 6 digits")]
        [RegularExpression(@"^[0-9]{6}$", ErrorMessage = "Verification code must contain 6 numeric digits")]
        [Display(Name = "6-Digit Security Code")]
        public string OtpCode { get; set; } = string.Empty;

        public string Purpose { get; set; } = "Login"; // "Login" or "Register"

        public bool RememberMe { get; set; } = false;

        public string? ReturnUrl { get; set; }
    }
}
