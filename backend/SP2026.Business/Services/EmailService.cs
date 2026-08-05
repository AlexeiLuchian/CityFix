using MimeKit;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Configuration;
using SP2026.Business.Interfaces;

namespace SP2026.Business.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;

    public EmailService(IConfiguration config)
    {
        _config = config;
    }

    public async Task SendEmailAsync(string to, string subject, string htmlMessage)
    {
        var settings = _config.GetSection("EmailSettings");

        // 1. Build the message using MimeKit
        using var message = new MimeMessage();
        message.From.Add(new MailboxAddress(settings["FromName"], settings["FromEmail"]!));
        message.To.Add(new MailboxAddress(null, to));
        message.Subject = subject;

        message.Body = new TextPart("html")
        {
            Text = htmlMessage
        };


        // 2. Send using MailKit's SmtpClient
        using var client = new SmtpClient();

        // Connect to the server (the 'false' here is for SecureSocketOptions.Auto)
        await client.ConnectAsync(settings["Host"], int.Parse(settings["Port"]), false);

        // Authenticate
        await client.AuthenticateAsync(settings["Username"], settings["Password"]);

        // Send and safely disconnect
        await client.SendAsync(message);
        await client.DisconnectAsync(true);

    }
}
