namespace CookMartin.Data.Models.Trivia;

public class SlideDto
{
    public int SlideId { get; set; }
    public int DeckId { get; set; }
    public int Position { get; set; }
    public int RoundNumber { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Text { get; set; }
    public string? PhotoUrl { get; set; }
    public string? VideoUrl { get; set; }
    public string? AudioUrl { get; set; }
    public string? QuestionType { get; set; }
    public string? OptionsJson { get; set; }
    public string? Answer { get; set; }
    public string? AcceptJson { get; set; }
    public decimal? Points { get; set; }
}
