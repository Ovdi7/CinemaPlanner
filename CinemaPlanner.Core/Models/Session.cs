namespace CinemaPlanner.Core.Models;

/// <summary>Сеанс: показ фільму в залі.</summary>
public class Session : IEntity
{
    public int Id { get; set; }
    public int FilmId { get; set; }
    public int HallId { get; set; }
    public DateTime Start { get; set; }
    public decimal Price { get; set; }
    public int SoldTickets { get; set; }
}
