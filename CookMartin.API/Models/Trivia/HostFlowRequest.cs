namespace CookMartin.API.Models.Trivia;

public class HostFlowRequest
{
    public string Phase { get; set; } = string.Empty;
    public int CurrentPosition { get; set; }
    public int? RecapPosition { get; set; }
}
