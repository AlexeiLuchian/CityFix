namespace SP2026.Business.Interfaces;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string htmlMessage);
}
