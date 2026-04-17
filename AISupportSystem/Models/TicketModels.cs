namespace AISupportSystem.Models
{
    //ОБработка заявок: Cоздание заявки
    public class CreateTicketRequest
    {
        public required string ClientName { get; set; }
        public required string ClientEmail { get; set; }
        public required string Subject { get; set; }
        public required string Message { get; set; }
    }
    // обработка заявки
    public class TicketAnalysis
    {
        public string Category { get; set; } = string.Empty;      // complaint, question, suggestion, technical
        public string Priority { get; set; } = string.Empty;      // low, medium, high, critical
        public string Sentiment { get; set; } = string.Empty;     // positive, neutral, negative
        public string SuggestedResponse { get; set; } = string.Empty;
        public string AssignedTo { get; set; } = string.Empty;    // support, sales, technical, billing
    }
    //  Информация о заявках (история)
    public class Ticket
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string Status { get; set; } = "new";

        public string ClientName { get; set; } = string.Empty;
        public string ClientEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;

        public TicketAnalysis? Analysis { get; set; }
        public string? OperatorResponse { get; set; }
    }
    // краткая инфа
    public class TicketListItem
    {
        public Guid Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? Category { get; set; }
        public string? Priority { get; set; }
    }
    // запрос на обновление
    public class UpdateTicketRequest
    {
        public string? Status { get; set; }
        public string? OperatorResponse { get; set; }
    }
}