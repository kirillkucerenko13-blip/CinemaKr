namespace CinemaCoursework.Models;

public class Movie
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Genre { get; set; } = "Драма";
    public int DurationMinutes { get; set; } = 120;
    public int AgeRating { get; set; } = 16;

    public List<Screening> Screenings { get; set; } = new();
}