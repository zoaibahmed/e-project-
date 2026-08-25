using System.Threading.Tasks;

namespace GiveAid.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string toEmail, string subject, string htmlBody);
        Task SendOtpVerificationEmailAsync(string toEmail, string userName, string otpCode, string purpose);
        Task SendWelcomeEmailAsync(string toEmail, string fullName);
        Task SendDonationReceiptAsync(string toEmail, string donorName, string transactionId, decimal amount, string causeName);
        Task SendProgrammeRegistrationEmailAsync(string toEmail, string userName, string programmeTitle, string dateLocation);
        Task SendQueryReplyEmailAsync(string toEmail, string userName, string querySubject, string replyMessage);
        Task SendFriendInvitationEmailAsync(string toEmail, string friendName, string senderName, string personalMessage);
    }
}
