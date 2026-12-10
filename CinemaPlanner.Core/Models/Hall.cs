namespace CinemaPlanner.Core.Models;

public class Hall : IEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Capacity { get; set; }
}
