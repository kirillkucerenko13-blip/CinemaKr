using CinemaCoursework.Data;
using CinemaCoursework.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<CinemaDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CinemaDbContext>();
    db.Database.EnsureCreated();
}

app.UseDefaultFiles();
app.UseStaticFiles();


app.MapGet("/api/movies", async (CinemaDbContext db) =>
    await db.Movies.OrderBy(m => m.Id).ToListAsync());

app.MapPost("/api/movies", async (Movie movie, CinemaDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(movie.Title))
        return Results.BadRequest("Назва фільму обов'язкова.");

    db.Movies.Add(movie);
    await db.SaveChangesAsync();
    return Results.Created($"/api/movies/{movie.Id}", movie);
});

app.MapDelete("/api/movies/{id:int}", async (int id, CinemaDbContext db) =>
{
    var movie = await db.Movies.FindAsync(id);
    if (movie is null) return Results.NotFound();

    db.Movies.Remove(movie);
    await db.SaveChangesAsync();
    return Results.NoContent();
});


app.MapGet("/api/halls", async (CinemaDbContext db) =>
    await db.Halls.OrderBy(h => h.Id).ToListAsync());


app.MapGet("/api/screenings", async (string? search, CinemaDbContext db) =>
{
    var query = db.Screenings
        .Include(s => s.Movie)
        .Include(s => s.Hall)
        .Include(s => s.Tickets)
        .AsQueryable();

    if (!string.IsNullOrWhiteSpace(search))
    {
        var term = search.Trim().ToLower();
        query = query.Where(s =>
            (s.Movie != null && s.Movie.Title.ToLower().Contains(term)) ||
            (s.Movie != null && s.Movie.Genre.ToLower().Contains(term)));
    }

    var result = await query
        .OrderBy(s => s.StartTime)
        .Select(s => new
        {
            s.Id,
            s.MovieId,
            MovieTitle = s.Movie != null ? s.Movie.Title : "",
            Genre = s.Movie != null ? s.Movie.Genre : "",
            s.HallId,
            HallName = s.Hall != null ? s.Hall.Name : "",
            TotalSeats = s.Hall != null ? s.Hall.TotalSeats : 0,
            OccupiedSeats = s.Tickets.Where(t => t.Status != "Cancelled").Select(t => t.SeatNumber).ToList(),
            s.StartTime,
            s.Price
        })
        .ToListAsync();

    return Results.Ok(result);
});

app.MapPost("/api/screenings", async (CreateScreeningDto dto, CinemaDbContext db) =>
{
    var movieExists = await db.Movies.AnyAsync(m => m.Id == dto.MovieId);
    var hallExists = await db.Halls.AnyAsync(h => h.Id == dto.HallId);
    if (!movieExists || !hallExists)
        return Results.BadRequest("Невірний фільм або зал.");

    var screening = new Screening
    {
        MovieId = dto.MovieId,
        HallId = dto.HallId,
        StartTime = DateTime.SpecifyKind(dto.StartTime, DateTimeKind.Utc),
        Price = dto.Price
    };

    db.Screenings.Add(screening);
    await db.SaveChangesAsync();
    return Results.Created($"/api/screenings/{screening.Id}", screening);
});

// --- КВИТКИ ---
app.MapGet("/api/tickets", async (CinemaDbContext db) =>
{
    var tickets = await db.Tickets
        .Include(t => t.Screening)
            .ThenInclude(s => s!.Movie)
        .Include(t => t.Screening)
            .ThenInclude(s => s!.Hall)
        .OrderByDescending(t => t.Id)
        .Select(t => new
        {
            t.Id,
            t.ScreeningId,
            MovieTitle = t.Screening != null && t.Screening.Movie != null ? t.Screening.Movie.Title : "",
            HallName = t.Screening != null && t.Screening.Hall != null ? t.Screening.Hall.Name : "",
            StartTime = t.Screening != null ? t.Screening.StartTime : DateTime.MinValue,
            Price = t.Screening != null ? t.Screening.Price : 0m,
            t.CustomerName,
            t.SeatNumber,
            t.Status
        })
        .ToListAsync();

    return Results.Ok(tickets);
});

app.MapPost("/api/tickets", async (CreateTicketDto dto, CinemaDbContext db) =>
{
    var screening = await db.Screenings
        .Include(s => s.Hall)
        .Include(s => s.Tickets)
        .FirstOrDefaultAsync(s => s.Id == dto.ScreeningId);

    if (screening is null || screening.Hall is null)
        return Results.NotFound("Сеанс не знайдено.");

    if (string.IsNullOrWhiteSpace(dto.CustomerName))
        return Results.BadRequest("Вкажіть ім'я глядача.");

    if (dto.SeatNumber < 1 || dto.SeatNumber > screening.Hall.TotalSeats)
        return Results.BadRequest($"Номер місця має бути в межах 1..{screening.Hall.TotalSeats}.");

    var isTaken = screening.Tickets.Any(t => t.SeatNumber == dto.SeatNumber && t.Status != "Cancelled");
    if (isTaken)
        return Results.Conflict("Це місце вже зайняте на обраний сеанс.");

    var ticket = new Ticket
    {
        ScreeningId = dto.ScreeningId,
        CustomerName = dto.CustomerName.Trim(),
        SeatNumber = dto.SeatNumber,
        Status = "Paid",
        PurchasedAt = DateTime.UtcNow
    };

    db.Tickets.Add(ticket);
    await db.SaveChangesAsync();

    return Results.Created($"/api/tickets/{ticket.Id}", new
    {
        ticket.Id,
        ticket.ScreeningId,
        ticket.CustomerName,
        ticket.SeatNumber,
        ticket.Status,
        ticket.PurchasedAt
    });
});

app.MapDelete("/api/tickets/{id:int}", async (int id, CinemaDbContext db) =>
{
    var ticket = await db.Tickets.FindAsync(id);
    if (ticket is null) return Results.NotFound();

    db.Tickets.Remove(ticket);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();

record CreateScreeningDto(int MovieId, int HallId, DateTime StartTime, decimal Price);
record CreateTicketDto(int ScreeningId, string CustomerName, int SeatNumber);