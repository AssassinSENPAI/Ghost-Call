using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using GhostCall.Models;
using System.Diagnostics;
using System.Collections.Generic;

namespace GhostCall.Services
{
    public class AnalysisService
    {
        private readonly HttpClient _httpClient;
        private const string ApiKey = "AIzaSyCwDxiXc5LMw035uB3-dgY15ag5j_X83wA";
        private readonly string _apiUrl = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash-preview-05-20:generateContent?key={ApiKey}";

        public AnalysisService()
        {
            _httpClient = new HttpClient { Timeout = System.TimeSpan.FromSeconds(180) };
        }

        private string ExtractJson(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var startIndex = text.IndexOf('{');
            if (startIndex == -1) return string.Empty;
            var endIndex = text.LastIndexOf('}');
            if (endIndex == -1) return string.Empty;
            return text.Substring(startIndex, endIndex - startIndex + 1);
        }

        public async Task AnalyzeAndScoreLeadAsync(Lead lead)
        {
            lead.AnalysisState = AnalysisState.Analyzing;
            try
            {
                var userQuery = $"""
                Act as an expert Sales Intelligence Analyst. My goal is to find "{lead.SearchGoal}".
                I have a promising lead: the business '{lead.Name}' at website '{lead.WebsiteUrl}'.

                Your task is to perform a deep analysis by searching the web for specific buying signals related to this lead. Prioritize recent information (last 6-12 months). Look for the following signals:
                1.  Funding & Financials: Have they recently received funding (Seed, Series A, etc.)? Are there news articles about their financial growth?
                2.  Hiring & Growth: Are they actively hiring, especially for roles that suggest expansion (e.g., sales, marketing, engineering)? Check their careers page and LinkedIn.
                3.  Expressed Need: Are there any blog posts, social media posts, or forum discussions from company employees that mention pain points relevant to my goal?
                4.  Intent on Website: Does their website have features that signal they are actively looking for solutions, like a "Request a Demo" page, detailed "Pricing" pages, or case studies about solving problems I can address?

                Based on the signals you find, provide the following in a JSON object:
                1.  A "score" from 1 to 100, representing their likelihood to convert for my goal. A high score means strong buying signals are present.
                2.  A concise "analysisNotes" string (under 30 words) summarizing the strongest buying signal you found. This should be a powerful email opening line.
                3.  A "tags" array of up to 3 short, actionable strings identifying the key signals found (e.g., "Series A Funding", "Hiring Sales Reps", "Complex Pricing Page", "Mentioned 'scalability issues' on Twitter").

                Return ONLY the raw JSON object.
                """;

                var payload = new { contents = new[] { new { parts = new[] { new { text = userQuery } } } }, tools = new[] { new { google_search = new { } } } };
                var response = await _httpClient.PostAsJsonAsync(_apiUrl, payload);
                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<JsonDocument>();
                var text = result.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();

                var jsonString = ExtractJson(text);
                if (string.IsNullOrEmpty(jsonString)) throw new System.Exception("AI analysis returned invalid format.");

                var analysisResult = JsonSerializer.Deserialize<AnalysisResult>(jsonString, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (analysisResult != null)
                {
                    lead.Score = analysisResult.Score;
                    lead.AnalysisNotes = analysisResult.AnalysisNotes;

                    // FIX: Clear and add to the ObservableCollection to trigger UI updates
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        lead.Tags.Clear();
                        if (analysisResult.Tags != null)
                        {
                            foreach (var tag in analysisResult.Tags)
                            {
                                lead.Tags.Add(tag);
                            }
                        }
                    });
                }
                lead.AnalysisState = AnalysisState.Completed;
            }
            catch (System.Exception ex)
            {
                Debug.WriteLine($"Error during AI analysis for {lead.Name}: {ex.Message}");
                lead.AnalysisState = AnalysisState.Failed;
                lead.AnalysisNotes = "AI analysis could not be completed.";
            }
        }

        private class AnalysisResult
        {
            public int Score { get; set; }
            public string AnalysisNotes { get; set; }
            public List<string> Tags { get; set; }
        }
    }
}

