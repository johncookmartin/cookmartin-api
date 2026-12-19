namespace CookMartin.Data.Models.Trivia;

public class GameDto
{
    public int GameId { get; set; }
    public int DeckId { get; set; }
    public string Phase { get; set; } = string.Empty;
    public int CurrentPosition { get; set; }
    public int? RecapPosition { get; set; }
    public bool ShowWinners { get; set; }
    public bool IsActive { get; set; }
    public string? MediaCommand { get; set; }
    public int MediaCommandSeq { get; set; }
    public string? MediaStatus { get; set; }
    public int? MediaStatusPosition { get; set; }
    public DateTime StartedDate { get; set; }
    public DateTime? EndedDate { get; set; }
    public DateTime? DismissedDate { get; set; }
}
