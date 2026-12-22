using MovieRental.Models;

namespace MovieRental.Repositories
{
    // Repository propre aux films : il garde les 6 méthodes du générique
    // et ajoute deux requêtes que le générique ne sait pas faire
    public interface IMovieRepository : IGenericRepository<Movie>
    {
        Task<List<Movie>> GetByGenreAsync(Guid genreId);
        Task<List<Movie>> GetAvailableAsync();
    }
}
