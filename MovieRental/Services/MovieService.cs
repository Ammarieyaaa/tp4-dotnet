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

        // ---------- I.5 : requêtes LINQ avancées ----------

        // 5. Projection (Select) : SQL ne lit que 3 colonnes, l'entité Movie n'est pas exposée
        public async Task<List<MovieListItemVm>> GetMovieListAsync()
        {
            return await _movies.Query()
                .OrderBy(m => m.Name)
                .Select(m => new MovieListItemVm
                {
                    Name = m.Name,
                    GenreName = m.Genre!.Name,
                    IsAvailable = m.IsAvailable
                })
                .ToListAsync();
        }

        // 6. Nombre de films par genre, du plus grand au plus petit, y compris les genres sans film.
        //    GroupBy sur les films ne donne que les genres qui ont au moins un film :
        //    on part donc de la liste des genres et on met 0 quand le genre n'est pas dans les groupes.
        public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
        {
            Dictionary<Guid, int> counts = await _movies.Query()
                .GroupBy(m => m.GenreId)
                .Select(g => new { GenreId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.GenreId, x => x.Count);

            List<Genre> genres = await _genres.Query().AsNoTracking().ToListAsync();

            return genres
                .Select(g => new GenreCountVm
                {
                    GenreName = g.Name,
                    MovieCount = counts.GetValueOrDefault(g.Id)   // 0 si aucun film
                })
                .OrderByDescending(x => x.MovieCount)
                .ThenBy(x => x.GenreName)
                .ToList();
        }

        // 7. Recherche avec filtres facultatifs : chaque Where n'est ajouté que si le filtre est rempli.
        //    Tant qu'on reste en IQueryable, rien n'est exécuté : un seul SQL à la fin.
        public async Task<List<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
        {
            IQueryable<Movie> query = _movies.Query();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string k = keyword.Trim().ToLower();
                query = query.Where(m => m.Name.ToLower().Contains(k));   // insensible à la casse
            }
            if (genreId.HasValue)
            {
                query = query.Where(m => m.GenreId == genreId.Value);
            }
            if (onlyAvailable)
            {
                query = query.Where(m => m.IsAvailable);
            }

            return await query
                .OrderBy(m => m.Name)
                .Select(m => new MovieListItemVm
                {
                    Name = m.Name,
                    GenreName = m.Genre!.Name,
                    IsAvailable = m.IsAvailable
                })
                .ToListAsync();
        }

        // 8. Vrai seulement si le genre existe (Any) et qu'aucun film n'est de ce genre (All)
        public async Task<bool> CanDeleteGenreAsync(Guid genreId)
        {
            bool exists = await _genres.Query().AnyAsync(g => g.Id == genreId);
            if (!exists)
            {
                return false;
            }

            return await _movies.Query().AllAsync(m => m.GenreId != genreId);
        }

        // SQL réellement envoyé pour la requête 4 (filtre + tri + pagination dans la base)
        public string GetAvailableByGenreSql(Guid genreId, string? sortOrder, int page, int pageSize)
        {
            IQueryable<Movie> query = _movies.Query()
                .Include(m => m.Genre)
                .Where(m => m.IsAvailable && m.GenreId == genreId);

            return Sort(query, sortOrder)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToQueryString();
        }

        // Version volontairement mauvaise : ToList() trop tôt.
        // Le SQL s'arrête là : TOUS les films sont lus, puis filtrés, triés et paginés en mémoire (C#).
        public async Task<List<Movie>> GetAvailableByGenreTooEarlyAsync(Guid genreId, string? sortOrder, int page, int pageSize)
        {
            List<Movie> all = await _movies.Query()
                .Include(m => m.Genre)
                .ToListAsync();                       // <- exécution immédiate ici

            IEnumerable<Movie> inMemory = all.Where(m => m.IsAvailable && m.GenreId == genreId);
            inMemory = sortOrder == "name_desc"
                ? inMemory.OrderByDescending(m => m.Name)
                : inMemory.OrderBy(m => m.Name);

            return inMemory
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }

        // Le seul SQL envoyé par la version « ToList() trop tôt »
        public string GetTooEarlySql()
        {
            return _movies.Query()
                .Include(m => m.Genre)
                .ToQueryString();
        }

        public async Task<Genre?> GetGenreAsync(Guid id)
        {
            return await _genres.GetByIdAsync(id);
        }

        // Règle métier : on ne supprime un genre que s'il ne contient aucun film (requête 8)
        public async Task<bool> DeleteGenreAsync(Guid id)
        {
            if (!await CanDeleteGenreAsync(id))
            {
                return false;
            }

            Genre? genre = await _genres.GetByIdAsync(id);
            if (genre == null)
            {
                return false;
            }

            _genres.Remove(genre);
            await _unitOfWork.SaveCatalogAsync();
            return true;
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
