using BlazorWasmTemplate.Models.Auth;
using BlazorWasmTemplate.Settings;
using MailKit;
using Microsoft.Extensions.Options;
using MailKit.Net.Smtp;
using MimeKit;

namespace BlazorWasmTemplate.Email;

public class CustomEmailSender : ICustomEmailSender<AppUser>
{
    private readonly EmailSettings _emailSettings;

    public CustomEmailSender(IOptions<EmailSettings> emailSettings)
    {
        _emailSettings = emailSettings.Value;
    }

    public async Task SendDefaultPasswordAsync(AppUser user, string email, string password, string subject)
    {
        var mimeMessage = new MimeMessage();
        mimeMessage.From.Add(MailboxAddress.Parse(_emailSettings.Username)); 
        mimeMessage.To.Add(MailboxAddress.Parse(_emailSettings.Username)); 
        mimeMessage.Bcc.Add(MailboxAddress.Parse(email));
        mimeMessage.Subject = subject;
        mimeMessage.Body = new TextPart(MimeKit.Text.TextFormat.Html)
        {
            Text = $"Default password: {password}"
        };
        
        await Send(mimeMessage); 
    }

    public async Task<bool> SendConfirmationLinkAsync(AppUser user, string email, string callbackUrl)
    {
        try
        {
            var mimeMessage = new MimeMessage();
            mimeMessage.From.Add(MailboxAddress.Parse(_emailSettings.Username));
            mimeMessage.To.Add(MailboxAddress.Parse(_emailSettings.Username));
            mimeMessage.Bcc.Add(MailboxAddress.Parse(email));
            mimeMessage.Subject = "Confirm email";
            mimeMessage.Body = new TextPart(MimeKit.Text.TextFormat.Html)
            {
                Text = $"<a href=\"{callbackUrl}\">Confirm email</a>"
            };

            await Send(mimeMessage);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<Tuple<bool, string>> SendEmail(List<string> emails, BodyBuilder bodyBuilder, string subject)
    {
        try
        {
            var mimeMessage = new MimeMessage();
            mimeMessage.From.Add(MailboxAddress.Parse(_emailSettings.Username)); 
            mimeMessage.To.Add(MailboxAddress.Parse(_emailSettings.Username)); 
            mimeMessage.Bcc.AddRange(emails.Select(MailboxAddress.Parse));
            mimeMessage.Subject = subject;
            mimeMessage.Body = bodyBuilder.ToMessageBody();
            
            await Send(mimeMessage);
            return new Tuple<bool, string>(true, string.Empty);
        }
        catch (Exception e)
        {
            return new Tuple<bool, string>(true, e.Message);
        }
    }

    public async Task<Tuple<bool, string>> SendEmail(List<string> emails, string subject, string body)
    {
        try
        {
            var mimeMessage = new MimeMessage();
            mimeMessage.From.Add(MailboxAddress.Parse(_emailSettings.Username)); 
            mimeMessage.To.Add(MailboxAddress.Parse(_emailSettings.Username)); 
            mimeMessage.Bcc.AddRange(emails.Select(MailboxAddress.Parse));
            mimeMessage.Subject = subject;
            mimeMessage.Body = new TextPart(MimeKit.Text.TextFormat.Html)
            {
                Text = body
            };
            
            await Send(mimeMessage);
            return new Tuple<bool, string>(true, string.Empty);
        } 
        catch(Exception e)
        {
            return new Tuple<bool, string>(true, e.Message);
        }
    }
    
    public async Task<bool> SendPasswordResetLink(string email, string? firstName, string? lastName, string callbackUrl)
    {
        try
        {
            var html = await File.ReadAllTextAsync("Templates/ResetPasswordEmail.html");
            html = html.Replace("{{callbackUrl}}", callbackUrl);
            
            html = html.Replace("{{FirstName}}", firstName);
            html = html.Replace("{{LastName}}", lastName);
            
            var mimeMessage = new MimeMessage();
            mimeMessage.From.Add(MailboxAddress.Parse(_emailSettings.Username));
            mimeMessage.To.Add(MailboxAddress.Parse(email));
            mimeMessage.Subject = "重設密碼";
            mimeMessage.Body = new TextPart(MimeKit.Text.TextFormat.Html)
            {
                Text = html
            };

            await Send(mimeMessage);
            return true;
        }
        catch
        {
            return false;
        }
    }

    
    private async Task Send(MimeMessage mimeMessage)
    {
        var smtp = new SmtpClient();
        await smtp.ConnectAsync(_emailSettings.Host, _emailSettings.Port, MailKit.Security.SecureSocketOptions.StartTls);
        await smtp.AuthenticateAsync(_emailSettings.Username, _emailSettings.Password);
        await smtp.SendAsync(mimeMessage);
        await smtp.DisconnectAsync(true); 
    }
}