using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    // Le service contient les règles et les requêtes LINQ (syntaxe méthode).
    // Il ne touche jamais un DbContext : il passe par les repositories et le Unit of Work.
    public class MovieService : IMovieService
    {
        private readonly IMovieRepository _movies;
        private readonly IGenericRepository<Genre> _genres;
        private readonly IUnitOfWork _unitOfWork;

        public MovieService(IMovieRepository movies, IGenericRepository<Genre> genres, IUnitOfWork unitOfWork)
        {
            _movies = movies;
            _genres = genres;
            _unitOfWork = unitOfWork;
        }

        // 1. Les films du genre choisi par l'utilisateur (par son nom, dans une liste)
        public async Task<List<Movie>> GetByGenreNameAsync(string genreName)
        {
            return await _movies.Query()
                .Include(m => m.Genre)
                .Where(m => m.Genre!.Name == genreName)
                .OrderBy(m => m.Name)
                .ToListAsync();
        }

        // 2. Tous les films, triés par nom puis par genre
        public async Task<List<Movie>> GetAllSortedAsync()
        {
            return await _movies.Query()
                .Include(m => m.Genre)
                .OrderBy(m => m.Name)
                .ThenBy(m => m.Genre!.Name)
                .ToListAsync();
        }

        // 3. Les films d'un GenreId : la requête existe déjà dans le repository
        public async Task<List<Movie>> GetByGenreIdAsync(Guid genreId)
        {
            return await _movies.GetByGenreAsync(genreId);
        }

        // 4. Les films disponibles d'un genre, triés et paginés
        public async Task<PagedResult<Movie>> GetAvailableByGenreAsync(Guid genreId, string? sortOrder,
                                                                       int page, int pageSize)
        {
            IQueryable<Movie> query = _movies.Query()
                .Include(m => m.Genre)
                .Where(m => m.IsAvailable && m.GenreId == genreId);

            return await ToPageAsync(Sort(query, sortOrder), page, pageSize);
        }

        // La liste du catalogue (tri et pagination du TP3)
        public async Task<PagedResult<Movie>> GetPageAsync(string? sortOrder, int page, int pageSize)
        {
            IQueryable<Movie> query = _movies.Query()
                .Include(m => m.Genre)
                .AsNoTracking();

            return await ToPageAsync(Sort(query, sortOrder), page, pageSize);
        }

        public async Task<Movie?> GetDetailsAsync(int id)
        {
            return await _movies.Query()
                .Include(m => m.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);
        }

        public async Task CreateAsync(Movie movie)
        {
            // Pas saisi par l'utilisateur : un nouveau film est toujours disponible
            movie.IsAvailable = true;
            await _movies.AddAsync(movie);
            await _unitOfWork.SaveCatalogAsync();
        }

        // On recharge le film et on ne change que les champs du formulaire :
        // IsAvailable garde sa valeur (un film loué reste loué)
        public async Task<bool> UpdateAsync(int id, string name, Guid genreId)
        {
            Movie? existing = await _movies.GetByIdAsync(id);
            if (existing == null)
            {
                return false;
            }

            existing.Name = name;
            existing.GenreId = genreId;
            await _unitOfWork.SaveCatalogAsync();
            return true;
        }

        public async Task DeleteAsync(int id)
        {
            Movie? movie = await _movies.GetByIdAsync(id);
            if (movie != null)
            {
                _movies.Remove(movie);
                await _unitOfWork.SaveCatalogAsync();
            }
        }

        public async Task<List<Genre>> GetGenresAsync()
        {
            return await _genres.Query()
                .AsNoTracking()
                .OrderBy(g => g.Name)
                .ToListAsync();
        }

        public async Task AddGenreAsync(Genre genre)
        {
            await _genres.AddAsync(genre);
            await _unitOfWork.SaveCatalogAsync();
        }

        // Tri : on ne fait qu'ajouter un ORDER BY à la requête, rien n'est encore exécuté
        private static IQueryable<Movie> Sort(IQueryable<Movie> query, string? sortOrder)
        {
            return sortOrder switch
            {
                "id_desc" => query.OrderByDescending(m => m.Id),
                "name" => query.OrderBy(m => m.Name),
                "name_desc" => query.OrderByDescending(m => m.Name),
                "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
                "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
                _ => query.OrderBy(m => m.Id)
            };
        }

        // Pagination : Skip/Take sont traduits en OFFSET ... FETCH dans le SQL
        private static async Task<PagedResult<Movie>> ToPageAsync(IQueryable<Movie> query, int page, int pageSize)
        {
            if (pageSize < 1 || pageSize > 50)
            {
                pageSize = 5;
            }

            int total = await query.CountAsync();
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            List<Movie> items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<Movie>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = total,
                TotalPages = totalPages
            };
        }
    }
}
