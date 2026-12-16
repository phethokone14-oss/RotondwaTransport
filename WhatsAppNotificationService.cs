using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ScholarTranp0rt.Models;

namespace ScholarTranp0rt.Services;

public class WhatsAppNotificationService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<WhatsAppNotificationService> _logger;

    public WhatsAppNotificationService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<WhatsAppNotificationService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<(bool Success, string Message)> SendStatusAlertAsync(StudentModel student, string status)
    {
        var section = _configuration.GetSection("WhatsApp");
        var enabled = section.GetValue<bool>("Enabled", true);
        if (!enabled)
        {
            return (false, "WhatsApp notifications are disabled in appsettings.json.");
        }

        var phoneNumberId = section["PhoneNumberId"]?.Trim();
        var accessToken = section["AccessToken"]?.Trim();
        var apiVersion = section["ApiVersion"]?.Trim();
        if (string.IsNullOrWhiteSpace(apiVersion)) apiVersion = "v22.0";

        var useTemplate = section.GetValue<bool>("UseTemplate", false);
        var templateName = section["TemplateName"]?.Trim();
        if (string.IsNullOrWhiteSpace(templateName)) templateName = "hello_world";
        var templateLang = section["TemplateLanguage"]?.Trim();
        if (string.IsNullOrWhiteSpace(templateLang)) templateLang = "en_US";

        var testOverride = section["TestRecipientOverride"]?.Trim();

        if (string.IsNullOrWhiteSpace(phoneNumberId) || string.IsNullOrWhiteSpace(accessToken))
        {
            return (false, "Meta WhatsApp credentials (PhoneNumberId / AccessToken) are not set in appsettings.json yet.");
        }

        var rawRecipient = !string.IsNullOrWhiteSpace(testOverride) ? testOverride : student.ParentPhone;
        var toNumber = FormatMetaPhoneNumber(rawRecipient);
        if (string.IsNullOrWhiteSpace(toNumber))
        {
            return (false, $"No valid phone number found for {student.ParentName}.");
        }

        var timeNow = DateTime.Now.ToString("HH:mm");
        var body = status switch
        {
            "PickedUp" => $"Rotondwa Transport: {student.FullName} has been picked up at {timeNow} and is on the way to {student.SchoolName}.",
            "DroppedOff" => $"Rotondwa Transport: {student.FullName} has been safely dropped off at {timeNow}.",
            _ => $"Rotondwa Transport: Status update for {student.FullName} - {status} at {timeNow}."
        };

        try
        {
            var url = $"https://graph.facebook.com/{apiVersion}/{phoneNumberId}/messages";
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            object payload = useTemplate
                ? new
                {
                    messaging_product = "whatsapp",
                    to = toNumber,
                    type = "template",
                    template = new
                    {
                        name = templateName,
                        language = new { code = templateLang }
                    }
                }
                : new
                {
                    messaging_product = "whatsapp",
                    recipient_type = "individual",
                    to = toNumber,
                    type = "text",
                    text = new
                    {
                        preview_url = false,
                        body = body
                    }
                };

            var json = JsonSerializer.Serialize(payload);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Meta WhatsApp alert sent to {ToNumber} for {StudentName} ({Status}).", toNumber, student.FullName, status);
                return (true, $"WhatsApp alert sent to {rawRecipient} for {student.FullName} ({status}).");
            }

            _logger.LogWarning("Meta WhatsApp error ({StatusCode}): {Body}", (int)response.StatusCode, responseBody);
            return (false, $"Meta WhatsApp error ({(int)response.StatusCode}): {responseBody}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send Meta WhatsApp alert for {StudentName}.", student.FullName);
            return (false, $"Failed to send WhatsApp alert: {ex.Message}");
        }
    }

    private static string FormatMetaPhoneNumber(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return string.Empty;

        // Meta Cloud API expects digits only in E.164 format without '+' (e.g. 27678377824)
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (string.IsNullOrWhiteSpace(digits))
            return string.Empty;

        if (digits.StartsWith("0") && digits.Length == 10)
        {
            digits = "27" + digits[1..];
        }

        return digits;
    }
}
