using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public interface IMovieService
    {
        // I.4 : requêtes LINQ demandées par l'énoncé
        Task<List<Movie>> GetByGenreNameAsync(string genreName);                       // 1
        Task<List<Movie>> GetAllSortedAsync();                                         // 2
        Task<List<Movie>> GetByGenreIdAsync(Guid genreId);                             // 3
        Task<PagedResult<Movie>> GetAvailableByGenreAsync(Guid genreId, string? sortOrder,
                                                          int page, int pageSize);     // 4

        // Utilisées par les pages du catalogue
        Task<PagedResult<Movie>> GetPageAsync(string? sortOrder, int page, int pageSize);
        Task<Movie?> GetDetailsAsync(int id);
        Task CreateAsync(Movie movie);
        Task<bool> UpdateAsync(int id, string name, Guid genreId);
        Task DeleteAsync(int id);

        Task<List<Genre>> GetGenresAsync();
        Task AddGenreAsync(Genre genre);
    }
}
