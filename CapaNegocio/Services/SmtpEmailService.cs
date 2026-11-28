using System.Net;
using System.Net.Mail;
using CapaNegocio.Interfaces;
using Microsoft.Extensions.Configuration;

namespace CapaNegocio.Services;

public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _configuration;

    public SmtpEmailService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task EnviarCorreoAsync(string destinatario, string asunto, string cuerpoHtml)
    {
        var host = _configuration["EmailSettings:SmtpHost"]
            ?? throw new InvalidOperationException("No está configurado EmailSettings:SmtpHost.");
        var port = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
        var username = _configuration["EmailSettings:Username"]
            ?? throw new InvalidOperationException("No está configurado EmailSettings:Username.");
        var password = _configuration["EmailSettings:Password"]
            ?? throw new InvalidOperationException("No está configurado EmailSettings:Password.");
        var from = _configuration["EmailSettings:From"] ?? username;

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(username, password)
        };

        using var mail = new MailMessage(from, destinatario, asunto, cuerpoHtml)
        {
            IsBodyHtml = true
        };

        await client.SendMailAsync(mail);
    }
}