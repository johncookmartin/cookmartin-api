namespace CookMartin.Data.Models.Trivia;

public class AnswerDto
{
    public Guid PlayerId { get; set; }
    public int SlideId { get; set; }
    public string Value { get; set; } = string.Empty;
    public decimal? AutoPoints { get; set; }
    public bool? IsMatched { get; set; }
    public decimal? OverridePoints { get; set; }
    public DateTime UpdatedDate { get; set; }
}
