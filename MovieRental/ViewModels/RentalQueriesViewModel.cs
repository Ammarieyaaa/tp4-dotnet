using MovieRental.Models;

namespace MovieRental.ViewModels
{
    // Page « Requêtes LINQ » des locations : requêtes 9 à 12 de I.5
    public class RentalQueriesViewModel
    {
        public int? CustomerId { get; set; }
        public int N { get; set; }
        public List<Customer> Customers { get; set; } = new List<Customer>();

        public List<RentalItemVm> LastRentals { get; set; } = new List<RentalItemVm>();          // 9
        public List<MovieRentalCountVm> MostRented { get; set; } = new List<MovieRentalCountVm>(); // 10
        public List<MovieListItemVm> NeverRented { get; set; } = new List<MovieListItemVm>();     // 11
        public double AverageRentalsPerCustomer { get; set; }                                      // 12
    }
}
