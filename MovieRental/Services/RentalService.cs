using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    // Louer un film modifie deux bases : Movie.IsAvailable (catalogue) et une ligne Rental (location).
    // Il n'y a pas de transaction commune aux deux bases : on sécurise avec
    // une compensation si la deuxième écriture échoue.
    // Le service passe par les repositories et le Unit of Work, jamais par un DbContext.
    public class RentalService : IRentalService
    {
        private readonly IGenericRepository<Rental> _rentals;
        private readonly IGenericRepository<Customer> _customers;
        private readonly IMovieRepository _movies;
        private readonly IUnitOfWork _unitOfWork;

        public RentalService(IGenericRepository<Rental> rentals, IGenericRepository<Customer> customers,
                             IMovieRepository movies, IUnitOfWork unitOfWork)
        {
            _rentals = rentals;
            _customers = customers;
            _movies = movies;
            _unitOfWork = unitOfWork;
        }

        public async Task<string?> RentAsync(int movieId, int customerId)
        {
            Movie? movie = await _movies.GetByIdAsync(movieId);
            if (movie == null)
            {
                return "Film introuvable.";
            }
            if (!movie.IsAvailable)
            {
                return "Ce film est déjà loué.";
            }

            bool customerExists = await _customers.Query().AnyAsync(c => c.Id == customerId);
            if (!customerExists)
            {
                return "Client introuvable.";
            }

            // Étape 1 (catalogue) : marquer le film comme loué
            movie.IsAvailable = false;
            await _unitOfWork.SaveCatalogAsync();

            // Étape 2 (location) : enregistrer la location
            try
            {
                await _rentals.AddAsync(new Rental
                {
                    MovieId = movieId,
                    CustomerId = customerId,
                    RentedAt = DateTime.UtcNow
                });
                await _unitOfWork.SaveRentalAsync();
            }
            catch (Exception)
            {
                // Compensation : la base location a échoué, on annule à la main l'étape 1
                movie.IsAvailable = true;
                await _unitOfWork.SaveCatalogAsync();
                return "La location n'a pas pu être enregistrée. Le film reste disponible.";
            }

            return null;
        }

        // 9. Les n dernières locations d'un client
        public async Task<List<RentalItemVm>> GetLastRentalsAsync(int customerId, int n)
        {
            var rentals = await _rentals.Query()
                .Where(r => r.CustomerId == customerId)
                .OrderByDescending(r => r.RentedAt)
                .Take(n)
                .ToListAsync();

            // Les titres sont dans l'autre base : une seule requête pour tous les films
            Dictionary<int, string> titles = await GetTitlesAsync(rentals.Select(r => r.MovieId));

            return rentals
                .Select(r => new RentalItemVm
                {
                    RentalId = r.Id,
                    MovieId = r.MovieId,
                    MovieTitle = titles.GetValueOrDefault(r.MovieId, "(film supprimé)"),
                    RentedAt = r.RentedAt
                })
                .ToList();
        }

        // 10. Les films les plus loués : regroupement par film, comptage, top N
        public async Task<List<MovieRentalCountVm>> GetMostRentedMoviesAsync(int top)
        {
            var counts = await _rentals.Query()
                .GroupBy(r => r.MovieId)
                .Select(g => new { MovieId = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(top)
                .ToListAsync();

            Dictionary<int, string> titles = await GetTitlesAsync(counts.Select(c => c.MovieId));

            return counts
                .Select(c => new MovieRentalCountVm
                {
                    MovieId = c.MovieId,
                    MovieTitle = titles.GetValueOrDefault(c.MovieId, "(film supprimé)"),
                    RentalCount = c.Count
                })
                .ToList();
        }

        // 11. Films jamais loués. Les locations et les films sont dans deux bases :
        //     1) on lit les Id des films loués (base location),
        //     2) on garde les films dont l'Id n'est pas dans cette liste (Contains -> NOT IN en SQL).
        public async Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync()
        {
            List<int> rentedIds = await _rentals.Query()
                .Select(r => r.MovieId)
                .Distinct()
                .ToListAsync();

            return await _movies.Query()
                .Where(m => !rentedIds.Contains(m.Id))
                .OrderBy(m => m.Name)
                .Select(m => new MovieListItemVm
                {
                    Name = m.Name,
                    GenreName = m.Genre!.Name,
                    IsAvailable = m.IsAvailable
                })
                .ToListAsync();
        }

        // 12. Moyenne du nombre de locations par client (les clients sans location comptent pour 0)
        public async Task<double> GetAverageRentalsPerCustomerAsync()
        {
            if (!await _customers.Query().AnyAsync())
            {
                return 0;   // AverageAsync lève une exception sur une liste vide
            }

            return await _customers.Query()
                .Select(c => c.Rentals.Count())
                .AverageAsync();
        }

        // ---------- I.6 / Q4 : un service qui traverse deux contextes ----------

        // Bonne version : exactement deux requêtes, quel que soit le nombre de locations.
        public async Task<List<RentalItemVm>> GetRentalHistoryAsync(int customerId)
        {
            // Requête 1 (RentalDbContext) : les locations du client
            List<Rental> rentals = await _rentals.Query()
                .Where(r => r.CustomerId == customerId)
                .OrderByDescending(r => r.RentedAt)
                .ToListAsync();

            // Requête 2 (CatalogDbContext) : les titres de TOUS ces films d'un coup (WHERE Id IN (...))
            Dictionary<int, string> titles = await GetTitlesAsync(rentals.Select(r => r.MovieId));

            // Jointure en mémoire, avec le dictionnaire
            return rentals
                .Select(r => new RentalItemVm
                {
                    RentalId = r.Id,
                    MovieId = r.MovieId,
                    MovieTitle = titles.GetValueOrDefault(r.MovieId, "(film supprimé)"),
                    RentedAt = r.RentedAt
                })
                .ToList();
        }

        // Ce qui ne marche pas : un join LINQ entre deux contextes.
        // EF Core ne peut pas traduire une requête qui mélange deux DbContext en un seul SQL :
        // il lève une InvalidOperationException à l'exécution.
        public async Task<List<RentalItemVm>> GetRentalHistoryWithJoinAsync(int customerId)
        {
            return await _rentals.Query()
                .Where(r => r.CustomerId == customerId)
                .Join(_movies.Query(),
                      r => r.MovieId,
                      m => m.Id,
                      (r, m) => new RentalItemVm
                      {
                          RentalId = r.Id,
                          MovieId = r.MovieId,
                          MovieTitle = m.Name,
                          RentedAt = r.RentedAt
                      })
                .ToListAsync();
        }

        // Ce qu'il faut éviter : le N+1. Une requête pour les locations,
        // puis UNE requête par location pour chercher le titre (N locations = N requêtes en plus).
        public async Task<List<RentalItemVm>> GetRentalHistoryNPlusOneAsync(int customerId)
        {
            List<Rental> rentals = await _rentals.Query()
                .Where(r => r.CustomerId == customerId)
                .OrderByDescending(r => r.RentedAt)
                .ToListAsync();

            var result = new List<RentalItemVm>();
            foreach (Rental r in rentals)
            {
                Movie? movie = await _movies.Query()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(m => m.Id == r.MovieId);   // une requête à chaque tour

                result.Add(new RentalItemVm
                {
                    RentalId = r.Id,
                    MovieId = r.MovieId,
                    MovieTitle = movie?.Name ?? "(film supprimé)",
                    RentedAt = r.RentedAt
                });
            }
            return result;
        }

        // Titres des films à partir de leurs Id : une seule requête (WHERE Id IN (...)), pas une par film
        private async Task<Dictionary<int, string>> GetTitlesAsync(IEnumerable<int> movieIds)
        {
            List<int> ids = movieIds.Distinct().ToList();

            return await _movies.Query()
                .Where(m => ids.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, m => m.Name);
        }
    }
}
