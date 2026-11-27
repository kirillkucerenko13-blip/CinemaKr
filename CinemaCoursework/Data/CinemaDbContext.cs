using CinemaCoursework.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaCoursework.Data;

public class CinemaDbContext : DbContext
{
    public CinemaDbContext(DbContextOptions<CinemaDbContext> options) : base(options)
    {
    }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Hall> Halls => Set<Hall>();
    public DbSet<Screening> Screenings => Set<Screening>();
    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Movie>(entity =>
        {
            entity.ToTable("movies");
            entity.Property(e => e.Title).HasMaxLength(120).IsRequired();
            entity.Property(e => e.Genre).HasMaxLength(60).IsRequired();
        });

        modelBuilder.Entity<Hall>(entity =>
        {
            entity.ToTable("halls");
            entity.Property(e => e.Name).HasMaxLength(60).IsRequired();
        });

        modelBuilder.Entity<Screening>(entity =>
        {
            entity.ToTable("screenings");
            entity.Property(e => e.Price).HasColumnType("numeric(10,2)");

            entity.HasOne(e => e.Movie)
                .WithMany(m => m.Screenings)
                .HasForeignKey(e => e.MovieId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Hall)
                .WithMany(h => h.Screenings)
                .HasForeignKey(e => e.HallId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.ToTable("tickets");
            entity.Property(e => e.CustomerName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired();

            // Заборона купити два квитки на одне місце в межах одного сеансу
            entity.HasIndex(e => new { e.ScreeningId, e.SeatNumber }).IsUnique();

            entity.HasOne(e => e.Screening)
                .WithMany(s => s.Tickets)
                .HasForeignKey(e => e.ScreeningId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Початкові тестові дані (seed)
        modelBuilder.Entity<Hall>().HasData(
            new Hall { Id = 1, Name = "Зал №1 (IMAX)", TotalSeats = 80 },
            new Hall { Id = 2, Name = "Зал №2 (Comfort)", TotalSeats = 50 }
        );

        modelBuilder.Entity<Movie>().HasData(
            new Movie { Id = 1, Title = "Інтерстеллар", Genre = "Фантастика", DurationMinutes = 169, AgeRating = 12 },
            new Movie { Id = 2, Title = "Дюна: Частина друга", Genre = "Пригоди", DurationMinutes = 166, AgeRating = 16 }
        );

        modelBuilder.Entity<Screening>().HasData(
            new Screening
            {
                Id = 1,
                MovieId = 1,
                HallId = 1,
                StartTime = DateTime.SpecifyKind(DateTime.Today.AddHours(18), DateTimeKind.Utc),
                Price = 220.00m
            },
            new Screening
            {
                Id = 2,
                MovieId = 2,
                HallId = 2,
                StartTime = DateTime.SpecifyKind(DateTime.Today.AddHours(20).AddMinutes(30), DateTimeKind.Utc),
                Price = 190.00m
            }
        );
    }
}