using MimeKit;

namespace BlazorWasmTemplate.Email;

public interface ICustomEmailSender<TUser> where TUser : class
{ 
    Task SendDefaultPasswordAsync(TUser user, string email, string password, string subject);
    Task<bool> SendConfirmationLinkAsync(TUser user, string email, string callbackUrl);
    Task<Tuple<bool, string>> SendEmail(List<string> emails, BodyBuilder bodyBuilder, string subject);
    Task<Tuple<bool, string>> SendEmail(List<string> emails, string subject, string body);
    Task<bool> SendPasswordResetLink(string email, string? firstName, string? lastName, string callbackUrl);
}