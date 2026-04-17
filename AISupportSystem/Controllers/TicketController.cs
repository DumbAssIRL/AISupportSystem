using AISupportSystem.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;

namespace AISupportSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TicketController : ControllerBase
    {
        // Хранилище заявок в памяти 
        private static readonly List<Ticket> _tickets = new();

        // Веб клиент для запросов к Ollama
        private static readonly HttpClient _httpClient = new()
        {
            BaseAddress = new Uri("http://localhost:11434/"),
            Timeout = TimeSpan.FromMinutes(2)
        };

        // Создание заявки с AI-анализом
        [HttpPost("create")]
        public async Task<IActionResult> CreateTicket([FromBody] CreateTicketRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest(new { error = "Сообщение не может быть пустым." });
            }

            try
            {
                //инструкция для AI
                var systemPrompt = @"Ты — профессиональный AI-ассистент службы поддержки. 
Проанализируй обращение клиента и верни СТРОГО валидный JSON без дополнительного текста.

ФОРМАТ ОТВЕТА:
{
    ""category"": ""complaint/question/suggestion/technical"",
    ""priority"": ""low/medium/high/critical"",
    ""sentiment"": ""positive/neutral/negative"",
    ""suggestedResponse"": ""готовый текст ответа клиенту на русском языке"",
    ""assignedTo"": ""support/sales/technical/billing""
}";

                // Запрос к Ollama API
                var ollamaRequest = new
                {
                    model = "gpt-oss:20b",
                    messages = new[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = $@"
Клиент: {request.ClientName} ({request.ClientEmail})
Тема: {request.Subject}
Обращение: {request.Message}" }
                    },
                    stream = false,
                    format = "json"
                };

                var jsonContent = JsonSerializer.Serialize(ollamaRequest);
                var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync("/api/chat", httpContent);

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(500, new { error = "Ошибка при обращении к AI-серверу." });
                }

                var responseBody = await response.Content.ReadAsStringAsync();
                var ollamaResponse = JsonSerializer.Deserialize<OllamaChatResponse>(responseBody,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                var aiRawResponse = ollamaResponse?.Message?.Content ?? "{}";

                // Очистка ответа
                aiRawResponse = aiRawResponse.Trim();
                if (aiRawResponse.StartsWith("```json"))
                    aiRawResponse = aiRawResponse.Substring(7);
                if (aiRawResponse.StartsWith("```"))
                    aiRawResponse = aiRawResponse.Substring(3);
                if (aiRawResponse.EndsWith("```"))
                    aiRawResponse = aiRawResponse.Substring(0, aiRawResponse.Length - 3);
                aiRawResponse = aiRawResponse.Trim();

                TicketAnalysis? analysis;
                try
                {
                    analysis = JsonSerializer.Deserialize<TicketAnalysis>(aiRawResponse,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                }
                catch
                {
                    // Если AI вернул битый JSON используем все умолчанию
                    analysis = new TicketAnalysis
                    {
                        Category = "question",
                        Priority = "medium",
                        Sentiment = "neutral",
                        SuggestedResponse = "Спасибо за обращение! Мы ответим в ближайшее время.",
                        AssignedTo = "support"
                    };
                }

                // Создаём и сохраняем заявку
                var ticket = new Ticket
                {
                    ClientName = request.ClientName,
                    ClientEmail = request.ClientEmail,
                    Subject = request.Subject,
                    Message = request.Message,
                    Analysis = analysis,
                    Status = "new"
                };

                _tickets.Add(ticket);
                return Ok(ticket);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Внутренняя ошибка: {ex.Message}" });
            }
        }
        //Получение списка заявок
        [HttpGet("list")]
        public IActionResult GetTicketList()
        {
            var list = _tickets
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new TicketListItem
                {
                    Id = t.Id,
                    CreatedAt = t.CreatedAt,
                    ClientName = t.ClientName,
                    Subject = t.Subject,
                    Status = t.Status,
                    Category = t.Analysis?.Category,
                    Priority = t.Analysis?.Priority
                })
                .ToList();

            return Ok(list);
        }
        //Получение одной заявки
        [HttpGet("{id}")]
        public IActionResult GetTicket(Guid id)
        {
            var ticket = _tickets.FirstOrDefault(t => t.Id == id);
            if (ticket == null)
                return NotFound(new { error = "Заявка не найдена." });

            return Ok(ticket);
        }
        // Обновление заявки
        [HttpPost("{id}/update")]
        public IActionResult UpdateTicket(Guid id, [FromBody] UpdateTicketRequest request)
        {
            var ticket = _tickets.FirstOrDefault(t => t.Id == id);
            if (ticket == null)
                return NotFound(new { error = "Заявка не найдена." });

            if (!string.IsNullOrWhiteSpace(request.Status))
                ticket.Status = request.Status;

            if (!string.IsNullOrWhiteSpace(request.OperatorResponse))
                ticket.OperatorResponse = request.OperatorResponse;

            return Ok(ticket);
        }

        // Вспомогательные классы для парсинга ответа Ollama
        private class OllamaChatResponse
        {
            public OllamaMessage? Message { get; set; }
        }

        private class OllamaMessage
        {
            public string? Content { get; set; }
        }
    }
}