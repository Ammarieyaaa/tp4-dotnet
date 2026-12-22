using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public interface IRentalService
    {
        // Renvoie null si la location a réussi, sinon le message d'erreur
        Task<string?> RentAsync(int movieId, int customerId);

        // Q11 : détails d'une location, seulement si elle appartient au client (contrôle de propriété)
        Task<RentalDetailsVm?> GetRentalDetailsAsync(int rentalId, int customerId);

        // I.5 : requêtes LINQ avancées (location)
        Task<List<RentalItemVm>> GetLastRentalsAsync(int customerId, int n);        // 9
        Task<List<MovieRentalCountVm>> GetMostRentedMoviesAsync(int top);           // 10
        Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync();                    // 11
        Task<double> GetAverageRentalsPerCustomerAsync();                           // 12

        // I.6 : historique d'un client (titre du film + date), à travers les deux contextes
        Task<List<RentalItemVm>> GetRentalHistoryAsync(int customerId);
        // Q4 : versions de comparaison (à ne pas utiliser)
        Task<List<RentalItemVm>> GetRentalHistoryWithJoinAsync(int customerId);   // join entre deux contextes
        Task<List<RentalItemVm>> GetRentalHistoryNPlusOneAsync(int customerId);   // N+1 requêtes
    }
}
