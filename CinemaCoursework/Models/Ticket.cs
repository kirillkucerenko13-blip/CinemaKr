namespace CinemaCoursework.Models;

public class Ticket
{
    public int Id { get; set; }
    public int ScreeningId { get; set; }
    public Screening? Screening { get; set; }

    public string CustomerName { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public string Status { get; set; } = "Paid"; // Paid, Reserved, Cancelled
    public DateTime PurchasedAt { get; set; } = DateTime.UtcNow;
}