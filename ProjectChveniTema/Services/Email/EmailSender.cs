using System.Net.Http.Json;
using ProjectChveniTema.Interfaces;

namespace ProjectChveniTema.Services.Email;

public class EmailSender : IEmailSender
{
    private readonly HttpClient _client;
    private readonly ILogger<EmailSender> _logger;
    private readonly string _senderName;
    private readonly string _senderEmail;

    public EmailSender(HttpClient client, IConfiguration config, ILogger<EmailSender> logger)
    {
        _logger = logger;

        var apiKey = config["Brevo:ApiKey"]
            ?? throw new InvalidOperationException("Brevo:ApiKey is missing");

        _senderName = config["Brevo:SenderName"] ?? "Zgapari";
        _senderEmail = config["Brevo:SenderEmail"]
            ?? throw new InvalidOperationException("Brevo:SenderEmail is missing");

        _client = client;
        _client.BaseAddress = new Uri("https://api.brevo.com/v3/");
        _client.DefaultRequestHeaders.Add("api-key", apiKey);
        _client.DefaultRequestHeaders.Add("accept", "application/json");
    }

    public async Task<bool> SendEmailAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        try
        {
            var payload = new
            {
                sender = new { name = _senderName, email = _senderEmail },
                to = new[] { new { email = to } },
                subject,
                htmlContent = htmlBody
            };

            var response = await _client.PostAsJsonAsync("smtp/email", payload, ct);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("Brevo error {Status}: {Error}", response.StatusCode, error);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To}", to);
            return false;
        }
    }
}