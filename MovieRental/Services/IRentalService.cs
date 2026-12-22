using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public interface IRentalService
    {
        // Renvoie null si la location a réussi, sinon le message d'erreur
        Task<string?> RentAsync(int movieId, int customerId);

        // I.5 : requêtes LINQ avancées (location)
        Task<List<RentalItemVm>> GetLastRentalsAsync(int customerId, int n);        // 9
        Task<List<MovieRentalCountVm>> GetMostRentedMoviesAsync(int top);           // 10
        Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync();                    // 11
        Task<double> GetAverageRentalsPerCustomerAsync();                           // 12
    }
}
