using MovieRental.Data;
using MovieRental.Models;
using Microsoft.EntityFrameworkCore;

namespace MovieRental.Services
{
    // Louer un film modifie deux bases : Movie.IsAvailable (catalogue) et une ligne Rental (location).
    // Il n'y a pas de transaction commune aux deux bases : on sécurise avec
    // une compensation si la deuxième écriture échoue.
    public class RentalService
    {
        private readonly CatalogDbContext _catalog;
        private readonly RentalDbContext _rental;

        public RentalService(CatalogDbContext catalog, RentalDbContext rental)
        {
            _catalog = catalog;
            _rental = rental;
        }

        // Renvoie null si la location a réussi, sinon le message d'erreur
        public async Task<string?> RentAsync(int movieId, int customerId)
        {
            Movie? movie = await _catalog.Movies.FindAsync(movieId);
            if (movie == null)
            {
                return "Film introuvable.";
            }
            if (!movie.IsAvailable)
            {
                return "Ce film est déjà loué.";
            }

            bool customerExists = await _rental.Customers.AnyAsync(c => c.Id == customerId);
            if (!customerExists)
            {
                return "Client introuvable.";
            }

            // Étape 1 (catalogue) : marquer le film comme loué
            movie.IsAvailable = false;
            await _catalog.SaveChangesAsync();

            // Étape 2 (location) : enregistrer la location
            try
            {
                _rental.Rentals.Add(new Rental
                {
                    MovieId = movieId,
                    CustomerId = customerId,
                    RentedAt = DateTime.UtcNow
                });
                await _rental.SaveChangesAsync();
            }
            catch (Exception)
            {
                // Compensation : la base location a échoué, on annule à la main l'étape 1
                movie.IsAvailable = true;
                await _catalog.SaveChangesAsync();
                return "La location n'a pas pu être enregistrée. Le film reste disponible.";
            }

            return null;
        }
    }
}
