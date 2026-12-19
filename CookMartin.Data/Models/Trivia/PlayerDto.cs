namespace CookMartin.Data.Models.Trivia;

public class PlayerDto
{
    public Guid PlayerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public Guid DeviceToken { get; set; }
    public bool IsRemoved { get; set; }
    public DateTime JoinedDate { get; set; }
}
