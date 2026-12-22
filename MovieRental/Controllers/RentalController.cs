using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers
{
    public class RentalController : Controller
    {
        private readonly IRentalService _rentals;
        private readonly ICustomerService _customers;

        public RentalController(IRentalService rentals, ICustomerService customers)
        {
            _rentals = rentals;
            _customers = customers;
        }

        // Page de démonstration des requêtes 9 à 12 de I.5
        public async Task<IActionResult> Requetes(int? customerId, int n = 3, int top = 3)
        {
            List<Customer> customers = await _customers.GetAllAsync();
            customerId ??= customers.FirstOrDefault()?.Id;

            var model = new RentalQueriesViewModel
            {
                CustomerId = customerId,
                N = n,
                Customers = customers,
                LastRentals = customerId == null ? new List<RentalItemVm>() : await _rentals.GetLastRentalsAsync(customerId.Value, n),
                MostRented = await _rentals.GetMostRentedMoviesAsync(top),
                NeverRented = await _rentals.GetNeverRentedMoviesAsync(),
                AverageRentalsPerCustomer = await _rentals.GetAverageRentalsPerCustomerAsync()
            };

            return View(model);
        }
    }
}
