using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text;
using System.Text.Json;
using AISupportSystem.Models;

namespace AISupportSystem.Pages
{
    public class IndexModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public IndexModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [BindProperty]
        public string ClientName { get; set; } = string.Empty;

        [BindProperty]
        public string ClientEmail { get; set; } = string.Empty;

        [BindProperty]
        public string Subject { get; set; } = string.Empty;

        [BindProperty]
        public string Message { get; set; } = string.Empty;

        public List<TicketListItem> Tickets { get; set; } = new();
        public Ticket? SelectedTicket { get; set; }
        public string ViewMode { get; set; } = "list";

        public void OnGet()
        {
            ViewMode = "list";
            LoadTicketsAsync().Wait();
        }

        public async Task OnGetDetailsAsync(Guid id)
        {
            ViewMode = "details";
            await LoadTicketsAsync();
            await LoadTicketDetailsAsync(id);
        }

        public async Task OnGetCreateAsync()
        {
            ViewMode = "create";
            await LoadTicketsAsync();
        }

        public async Task<IActionResult> OnPostCreateAsync()
        {
            if (string.IsNullOrWhiteSpace(Message))
            {
                ModelState.AddModelError("", "Сообщение не может быть пустым");
                await LoadTicketsAsync();
                return Page();
            }

            try
            {
                var client = _httpClientFactory.CreateClient();
                var apiUrl = "http://localhost:5171/api/Ticket/create";

                var requestData = new
                {
                    clientName = ClientName,
                    clientEmail = ClientEmail,
                    subject = Subject,
                    message = Message
                };

                var jsonContent = new StringContent(
                    JsonSerializer.Serialize(requestData),
                    Encoding.UTF8,
                    "application/json");

                var response = await client.PostAsync(apiUrl, jsonContent);

                if (response.IsSuccessStatusCode)
                {
                    ClientName = string.Empty;
                    ClientEmail = string.Empty;
                    Subject = string.Empty;
                    Message = string.Empty;
                    TempData["Success"] = "✅ Заявка успешно создана и проанализирована AI!";
                    return RedirectToPage("Index");
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    ModelState.AddModelError("", $"Ошибка сервера: {error}");
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Ошибка соединения: {ex.Message}");
            }

            await LoadTicketsAsync();
            return Page();
        }

        private async Task LoadTicketsAsync()
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                var apiUrl = "http://localhost:5171/api/Ticket/list";
                var response = await client.GetAsync(apiUrl);
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    Tickets = JsonSerializer.Deserialize<List<TicketListItem>>(content,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
                }
            }
            catch { Tickets = new(); }
        }

        private async Task LoadTicketDetailsAsync(Guid id)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                var apiUrl = $"http://localhost:5171/api/Ticket/{id}";
                var response = await client.GetAsync(apiUrl);
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    SelectedTicket = JsonSerializer.Deserialize<Ticket>(content,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                }
            }
            catch { SelectedTicket = null; }
        }

        public string GetPriorityColor(string? priority)
        {
            return priority switch
            {
                "critical" => "bg-red-600",
                "high" => "bg-orange-500",
                "medium" => "bg-yellow-500",
                "low" => "bg-green-500",
                _ => "bg-gray-400"
            };
        }

        public string GetStatusText(string status)
        {
            return status switch
            {
                "new" => "Новая",
                "in_progress" => "В работе",
                "resolved" => "Решена",
                "closed" => "Закрыта",
                _ => status
            };
        }
    }
}