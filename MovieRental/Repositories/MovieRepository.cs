using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Repositories
{
    // Hérite du repository générique (les films sont dans la base catalogue)
    public class MovieRepository : GenericRepository<CatalogDbContext, Movie>, IMovieRepository
    {
        public MovieRepository(CatalogDbContext context) : base(context)
        {
        }

        // Films d'un genre, avec leur genre chargé (eager loading)
        public async Task<List<Movie>> GetByGenreAsync(Guid genreId)
        {
            return await _dbSet
                .Include(m => m.Genre)
                .Where(m => m.GenreId == genreId)
                .ToListAsync();
        }

        // Films disponibles, avec leur genre chargé (eager loading)
        public async Task<List<Movie>> GetAvailableAsync()
        {
            return await _dbSet
                .Include(m => m.Genre)
                .Where(m => m.IsAvailable)
                .ToListAsync();
        }
    }
}