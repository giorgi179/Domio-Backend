namespace ProjectChveniTema.Interfaces;

public interface IEmailSender
{
    Task<bool> SendEmailAsync(string to, string subject, string htmlBody, CancellationToken ct = default);
}