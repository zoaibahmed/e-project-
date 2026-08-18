using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace GiveAid.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            try
            {
                var smtpHost = _configuration["Smtp:Host"];
                var smtpPortStr = _configuration["Smtp:Port"];
                var smtpUser = _configuration["Smtp:Username"];
                var smtpPass = _configuration["Smtp:Password"];
                var fromEmail = _configuration["Smtp:From"] ?? "no-reply@giveaid.org";

                if (string.IsNullOrWhiteSpace(smtpHost) || string.IsNullOrWhiteSpace(smtpUser))
                {
                    _logger.LogInformation("[DEV EMAIL FALLBACK] To: {ToEmail} | Subject: {Subject}\nBody Preview:\n{Body}", 
                        toEmail, subject, htmlBody.Length > 200 ? htmlBody.Substring(0, 200) + "..." : htmlBody);
                    return;
                }

                int port = int.TryParse(smtpPortStr, out var p) ? p : 587;

                using var client = new SmtpClient(smtpHost, port)
                {
                    Credentials = new NetworkCredential(smtpUser, smtpPass),
                    EnableSsl = true
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail, "Give-AID Platform"),
                    Subject = subject,
                    Body = htmlBody,
                    IsBodyHtml = true
                };

                mailMessage.To.Add(toEmail);
                await client.SendMailAsync(mailMessage);
                _logger.LogInformation("Email successfully sent to {ToEmail}", toEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {ToEmail}. Fallback logged safely.", toEmail);
            }
        }

        public async Task SendWelcomeEmailAsync(string toEmail, string fullName)
        {
            string body = $@"
                <div style='font-family: Arial, sans-serif; padding: 20px; color: #333;'>
                    <h2 style='color: #0f766e;'>Welcome to Give-AID, {fullName}!</h2>
                    <p>Thank you for registering with <strong>Give-AID</strong> - <em>Together, We Can Make a Difference</em>.</p>
                    <p>You can now browse welfare causes, register for community programmes, submit queries, and track all your contributions from your personal dashboard.</p>
                    <hr style='border: none; border-top: 1px solid #eee; margin: 20px 0;'>
                    <p style='font-size: 12px; color: #777;'>Give-AID Humanitarian Platform &copy; {DateTime.UtcNow.Year}</p>
                </div>";
            await SendEmailAsync(toEmail, "Welcome to Give-AID Platform", body);
        }

        public async Task SendDonationReceiptAsync(string toEmail, string donorName, string transactionId, decimal amount, string causeName)
        {
            string body = $@"
                <div style='font-family: Arial, sans-serif; padding: 20px; color: #333; max-width: 600px; border: 1px solid #e2e8f0; border-radius: 8px;'>
                    <h2 style='color: #0f766e;'>Donation Receipt &amp; Confirmation</h2>
                    <p>Dear {donorName},</p>
                    <p>Thank you for your generous contribution to <strong>{causeName}</strong>!</p>
                    <table style='width: 100%; border-collapse: collapse; margin: 20px 0;'>
                        <tr><td style='padding: 8px; border-bottom: 1px solid #edf2f7; font-weight: bold;'>Transaction ID:</td><td style='padding: 8px; border-bottom: 1px solid #edf2f7;'>{transactionId}</td></tr>
                        <tr><td style='padding: 8px; border-bottom: 1px solid #edf2f7; font-weight: bold;'>Amount:</td><td style='padding: 8px; border-bottom: 1px solid #edf2f7; color: #0f766e; font-size: 18px; font-weight: bold;'>${amount:N2}</td></tr>
                        <tr><td style='padding: 8px; border-bottom: 1px solid #edf2f7; font-weight: bold;'>Date:</td><td style='padding: 8px; border-bottom: 1px solid #edf2f7;'>{DateTime.UtcNow:f} UTC</td></tr>
                        <tr><td style='padding: 8px; border-bottom: 1px solid #edf2f7; font-weight: bold;'>Status:</td><td style='padding: 8px; border-bottom: 1px solid #edf2f7; color: #16a34a;'>Successful</td></tr>
                    </table>
                    <p>Your support brings hope and tangible help to those who need it most.</p>
                </div>";
            await SendEmailAsync(toEmail, $"Give-AID Donation Receipt [{transactionId}]", body);
        }

        public async Task SendProgrammeRegistrationEmailAsync(string toEmail, string userName, string programmeTitle, string dateLocation)
        {
            string body = $@"
                <div style='font-family: Arial, sans-serif; padding: 20px; color: #333;'>
                    <h2 style='color: #0f766e;'>Programme Registration Confirmed</h2>
                    <p>Dear {userName},</p>
                    <p>Your interest has been registered for the programme: <strong>{programmeTitle}</strong>.</p>
                    <p><strong>Details:</strong> {dateLocation}</p>
                    <p>We look forward to having you join us in making a difference!</p>
                </div>";
            await SendEmailAsync(toEmail, $"Registration Confirmed: {programmeTitle}", body);
        }

        public async Task SendQueryReplyEmailAsync(string toEmail, string userName, string querySubject, string replyMessage)
        {
            string body = $@"
                <div style='font-family: Arial, sans-serif; padding: 20px; color: #333;'>
                    <h2 style='color: #0f766e;'>Update on Your Query</h2>
                    <p>Dear {userName},</p>
                    <p>An administrator has responded to your query regarding <strong>""{querySubject}""</strong>:</p>
                    <blockquote style='background: #f8fafc; padding: 15px; border-left: 4px solid #0f766e; margin: 15px 0;'>
                        {replyMessage}
                    </blockquote>
                    <p>You can view full details in your User Dashboard.</p>
                </div>";
            await SendEmailAsync(toEmail, $"Reply to Query: {querySubject}", body);
        }

        public async Task SendFriendInvitationEmailAsync(string toEmail, string friendName, string senderName, string personalMessage)
        {
            string note = string.IsNullOrWhiteSpace(personalMessage) 
                ? "" 
                : $"<p><em>Personal Note from {senderName}:</em><br>\"{personalMessage}\"</p>";

            string body = $@"
                <div style='font-family: Arial, sans-serif; padding: 20px; color: #333;'>
                    <h2 style='color: #0f766e;'>{senderName} invited you to join Give-AID!</h2>
                    <p>Hello {friendName},</p>
                    <p>Your friend <strong>{senderName}</strong> wants to invite you to join <strong>Give-AID</strong>, a platform dedicated to supporting NGOs, humanitarian causes, and welfare programmes.</p>
                    {note}
                    <p><a href='#' style='display: inline-block; padding: 10px 20px; background-color: #0f766e; color: #fff; text-decoration: none; border-radius: 5px;'>Explore Give-AID Now</a></p>
                </div>";
            await SendEmailAsync(toEmail, $"{senderName} invited you to Give-AID", body);
        }
    }
}
