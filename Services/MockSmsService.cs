using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace KMS_Project.Services
{
    public class MockSmsService : ISmsService
    {
        private readonly ILogger<MockSmsService> _logger;
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;

        public MockSmsService(ILogger<MockSmsService> logger, IConfiguration configuration, HttpClient httpClient)
        {
            _logger = logger;
            _configuration = configuration;
            _httpClient = httpClient;
        }

        public async Task SendSmsAsync(string number, string message)
        {
            // 1. Log to console so you can still log in even if the free SMS fails
            _logger.LogWarning($"\n=========================================\n" +
                               $"[MFA SECURITY CODE]\n" +
                               $"Sending to {number}\n" +
                               $"Message: {message}\n" +
                               $"=========================================\n");

            // 2. Send REAL SMS using Semaphore (Standard for Philippines)
            // Note: Semaphore gives 100 FREE credits when you sign up.
            try
            {
                // Replace "YOUR_SEMAPHORE_API_KEY" with your actual free API key from https://semaphore.co/
                var apiKey = _configuration["Semaphore:ApiKey"];
                
                if (!string.IsNullOrEmpty(apiKey))
                {
                    var payload = new FormUrlEncodedContent(new[]
                    {
                        new KeyValuePair<string, string>("apikey", apiKey),
                        new KeyValuePair<string, string>("number", number),
                        new KeyValuePair<string, string>("message", message),
                        new KeyValuePair<string, string>("sendername", "SEMAPHORE") // Default free sender name
                    });

                    var response = await _httpClient.PostAsync("https://api.semaphore.co/api/v4/messages", payload);
                    var responseString = await response.Content.ReadAsStringAsync();

                    _logger.LogInformation($"Semaphore API Response: {responseString}");
                }
                else
                {
                    _logger.LogWarning("Semaphore API Key not set. Showing OTP in console only.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send real SMS: {ex.Message}");
            }
        }
    }
}
