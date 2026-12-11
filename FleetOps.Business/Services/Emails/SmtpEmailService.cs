using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace FleetOps.Services;

public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _configuration;

    public SmtpEmailService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        var host = _configuration["EmailSettings:Host"]!;
        var port = int.Parse(_configuration["EmailSettings:Port"]!);
        var username = _configuration["EmailSettings:Username"]!;
        var password = _configuration["EmailSettings:Password"]!;

        using var message = new MailMessage(username, to, subject, body);
        message.IsBodyHtml = true;

        using var client = new SmtpClient(host, port)
        {
            Credentials = new NetworkCredential(username, password),
            EnableSsl = true
        };

        await client.SendMailAsync(message);
    }
}