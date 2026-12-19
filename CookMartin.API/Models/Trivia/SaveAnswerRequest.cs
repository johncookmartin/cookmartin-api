namespace CookMartin.API.Models.Trivia;

public class SaveAnswerRequest
{
    public Guid PlayerId { get; set; }
    public Guid DeviceToken { get; set; }
    public int SlideId { get; set; }
    public string Value { get; set; } = string.Empty;
}
