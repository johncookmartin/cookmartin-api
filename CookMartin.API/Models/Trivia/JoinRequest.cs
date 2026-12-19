namespace CookMartin.API.Models.Trivia;

public class JoinRequest
{
    public string Name { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public bool ConfirmRejoin { get; set; }
}
