using MailKit.Net.Smtp;
using MimeKit;
using backend.Models;

namespace backend.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string message, string fromEmail = null, List<string> attachmentFilePaths = null)
        {
            var emailSettings = _configuration.GetSection("EmailSettings");
            var mimeMessage = new MimeMessage();

            if (!string.IsNullOrEmpty(fromEmail))
            {
                mimeMessage.From.Add(new MailboxAddress(fromEmail, fromEmail));
            }
            else
            {
                mimeMessage.From.Add(new MailboxAddress(emailSettings["SenderName"], emailSettings["SenderEmail"]));
            }

            mimeMessage.To.Add(new MailboxAddress(toEmail, toEmail));
            mimeMessage.Subject = subject;

            var builder = new BodyBuilder();
            builder.HtmlBody = message;

            // Add attachments
            if (attachmentFilePaths != null && attachmentFilePaths.Any())
            {
                foreach (var filePath in attachmentFilePaths)
                {
                    if (System.IO.File.Exists(filePath))
                    {
                        builder.Attachments.Add(filePath);
                    }
                    else
                    {
                        // Log a warning if file not found
                        // _logger.LogWarning($"Attachment file not found: {filePath}");
                    }
                }
            }

            mimeMessage.Body = builder.ToMessageBody();

            using (var client = new SmtpClient())
            {
                await client.ConnectAsync(emailSettings["SmtpServer"], int.Parse(emailSettings["Port"]), MailKit.Security.SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(emailSettings["SenderEmail"], emailSettings["Password"]);
                await client.SendAsync(mimeMessage);
                await client.DisconnectAsync(true);
            }
        }
    }
}
