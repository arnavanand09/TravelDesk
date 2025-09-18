namespace backend.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string toEmail, string subject, string message, string fromEmail = null, List<string> attachmentFilePaths = null);
    }
}
