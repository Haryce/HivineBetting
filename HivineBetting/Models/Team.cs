namespace HivineBetting.Models;

public class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DisciplineId { get; set; }
    public string? LogoUrl { get; set; }
}
