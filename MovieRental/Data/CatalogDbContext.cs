using System.Text.Json;
using MovieRental.Models;          // pour Movie et Genre
using Microsoft.EntityFrameworkCore;   // pour DbContext et DbSet

namespace MovieRental.Data
{
    public class CatalogDbContext : DbContext
    {
        // Le constructeur reçoit les options (quel serveur, quelle base) et les transmet à EF Core
        public CatalogDbContext(DbContextOptions<CatalogDbContext> options)
            : base(options)
        {
        }

        // Chaque DbSet devient une table de la base
        public DbSet<Movie> Movies { get; set; }
        public DbSet<Genre> Genres { get; set; }

        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);

            // Relation 1-N Genre -> Movies, écrite en API Fluent.
            // Restrict : on ne peut pas supprimer un genre qui contient encore des films.
            mb.Entity<Movie>()
                .HasOne(m => m.Genre)
                .WithMany(g => g.Movies)
                .HasForeignKey(m => m.GenreId)
                .OnDelete(DeleteBehavior.Restrict);

            // Seed des genres, lus depuis Data/Seed/genres.json (copié dans bin/ par le .csproj)
            var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
            var genres = JsonSerializer.Deserialize<List<Genre>>(
                             File.ReadAllText(path),
                             new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                         ?? new List<Genre>();

            // HasData n'accepte que les clés et les colonnes : on ne passe pas la collection Movies
            mb.Entity<Genre>().HasData(genres.Select(g => new { g.Id, g.Name }));

            // Identifiants stables, copiés du JSON (jamais Guid.NewGuid() ici)
            var action = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285");
            var scienceFiction = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

            mb.Entity<Movie>().HasData(
                new Movie { Id = 1, Name = "Inception", GenreId = scienceFiction, IsAvailable = true },
                new Movie { Id = 2, Name = "Gladiator", GenreId = action, IsAvailable = true },
                new Movie { Id = 3, Name = "Interstellar", GenreId = scienceFiction, IsAvailable = true });
        }
    }
}
