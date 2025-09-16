using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace GhostCall.Services
{
    // Handles sending emails via the EmailJS service.
    public class EmailJsService
    {
        private readonly HttpClient _httpClient = new();
        private const string ApiUrl = "https://api.emailjs.com/api/v1.0/email/send";
        private const string PublicKey = "_EIfkE56DimyRbbpZ";
        private const string ServiceId = "service_mnkbdyl";
        private const string TemplateId = "template_zshghs9";

        public async Task SendEmailAsync(string toEmail, string businessName, string fromName, string subject, string message)
        {
            var payload = new
            {
                service_id = ServiceId,
                template_id = TemplateId,
                user_id = PublicKey,
                template_params = new
                {
                    to_email = toEmail,
                    business_name = businessName,
                    from_name = fromName,
                    subject = subject,
                    message = message
                }
            };

            var response = await _httpClient.PostAsJsonAsync(ApiUrl, payload);
            response.EnsureSuccessStatusCode();
        }
    }
}
