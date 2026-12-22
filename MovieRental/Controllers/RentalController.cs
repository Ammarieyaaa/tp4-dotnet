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

        // I.6 : historique des locations d'un client (titre du film + date).
        // mode = "join" ou "n1" : versions de comparaison pour la Q4.
        public async Task<IActionResult> Historique(int? customerId, string? mode)
        {
            List<Customer> customers = await _customers.GetAllAsync();
            customerId ??= customers.FirstOrDefault()?.Id;

            ViewData["Customers"] = customers;
            ViewData["CustomerId"] = customerId;
            ViewData["Mode"] = mode;

            // mode = "join" lève une InvalidOperationException (Q4) : on la laisse remonter,
            // la page d'erreur de développement l'affiche avec sa pile d'appels
            List<RentalItemVm> history = customerId == null
                ? new List<RentalItemVm>()
                : mode switch
                {
                    "join" => await _rentals.GetRentalHistoryWithJoinAsync(customerId.Value),
                    "n1" => await _rentals.GetRentalHistoryNPlusOneAsync(customerId.Value),
                    _ => await _rentals.GetRentalHistoryAsync(customerId.Value)
                };

            return View(history);
        }
    }
}
