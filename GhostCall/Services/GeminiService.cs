using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using GhostCall.Models;
using System;
using System.Diagnostics;

namespace GhostCall.Services
{
    public class GeminiService
    {
        private readonly HttpClient _httpClient;
        private const string ApiKey = "AIzaSyCwDxiXc5LMw035uB3-dgY15ag5j_X83wA";
        private readonly string _apiUrl = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash-preview-05-20:generateContent?key={ApiKey}";

        public GeminiService()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(180);
        }

        private string ExtractJson(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            // Handle both array and object JSON responses
            var firstChar = text.IndexOfAny(new[] { '{', '[' });
            if (firstChar == -1) return string.Empty;
            var lastChar = text[firstChar] == '{' ? text.LastIndexOf('}') : text.LastIndexOf(']');
            if (lastChar == -1) return string.Empty;

            return text.Substring(firstChar, lastChar - firstChar + 1);
        }

        public async Task<List<Lead>> FindBusinessesAsync(string location, string searchGoal)
        {
            string locationQuery = string.IsNullOrWhiteSpace(location) ? "in any major US city" : $"in '{location}'";

            string goalInstruction = string.IsNullOrWhiteSpace(searchGoal)
                ? "Find a list of 20 varied small businesses (e.g., florists, bakeries, auto repair shops)."
                : $"My goal is to find '{searchGoal}'. With that goal in mind, find a list of 20 small businesses that would be strong potential clients.";

            var userQuery = $"""
            {goalInstruction} The businesses should be located {locationQuery}.
            For each business, provide its official name, its website URL, a public email, and any social media links.
            Most importantly, provide a "justification" that directly and logically explains WHY this specific business is a good match for my stated goal. The justification is the most critical part.

            CRITICAL: Only return businesses for which you can find a real, verifiable website URL and a public email address. Do not invent information.
            Return the result as a single, valid JSON array of objects. Each object must have these keys: "name", "website_url", "email", "socials", and "justification".
            Output ONLY the raw JSON array.
            """;

            var payload = new { contents = new[] { new { parts = new[] { new { text = userQuery } } } }, tools = new[] { new { google_search = new { } } } };

            var response = await _httpClient.PostAsJsonAsync(_apiUrl, payload);
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"API request failed with status code {response.StatusCode}. Details: {errorContent}");
            }

            var result = await response.Content.ReadFromJsonAsync<JsonDocument>();
            var text = result.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            Debug.WriteLine($"RAW AI RESPONSE (FindBusinesses): {text}");

            var jsonString = ExtractJson(text);
            if (string.IsNullOrEmpty(jsonString)) throw new Exception("AI returned a non-JSON response.");

            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                return JsonSerializer.Deserialize<List<Lead>>(jsonString, options) ?? new List<Lead>();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CRITICAL DESERIALIZATION ERROR: {ex.Message}");
                throw new Exception("Failed to process the data from the AI. The format may be unexpected.");
            }
        }

        public async Task<(string Subject, string Body)> DraftEmailAsync(Lead lead, UserProfile user)
        {
            string justification = lead.AnalysisState == AnalysisState.Completed && !string.IsNullOrWhiteSpace(lead.AnalysisNotes)
                ? lead.AnalysisNotes
                : lead.Justification;

            var userQuery = $"""
            My name is {user.Name} from {user.BusinessName}. My business specializes in: "{user.BusinessDescription}". My goal for this email is to get the prospect to '{user.DesiredCta}'.
            I am contacting a business named '{lead.Name}'. My specific reason for contacting them, which is related to my specialization, is: "{justification}".

            Based on all this information, generate a professional, persuasive, and concise cold email. The email should be friendly and focus on the potential business value I can provide, leading them toward my desired call to action.
            
            Return the result as a JSON object with two keys: "subject" and "body". The body should be a single string with newline characters (\n) for paragraphs.
            Output ONLY the raw JSON object.
            """;

            var payload = new { contents = new[] { new { parts = new[] { new { text = userQuery } } } }, generationConfig = new { responseMimeType = "application/json" } };

            var response = await _httpClient.PostAsJsonAsync(_apiUrl, payload);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<JsonDocument>();
            var text = result.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            Debug.WriteLine($"RAW AI RESPONSE (DraftEmail): {text}");

            var jsonString = ExtractJson(text);
            if (string.IsNullOrWhiteSpace(jsonString)) return ("", "");

            var emailContent = JsonSerializer.Deserialize<Dictionary<string, string>>(jsonString, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (emailContent != null && emailContent.TryGetValue("subject", out var subject) && emailContent.TryGetValue("body", out var body))
            {
                return (subject, body);
            }
            return ("", "");
        }
    }
}

