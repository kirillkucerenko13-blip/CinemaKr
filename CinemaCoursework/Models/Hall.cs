namespace CinemaCoursework.Models;

public class Hall
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int TotalSeats { get; set; } = 60;

    public List<Screening> Screenings { get; set; } = new();
}