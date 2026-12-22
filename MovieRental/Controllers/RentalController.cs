using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers
{
    public class RentalController : Controller
    {
        private readonly IRentalService _rentals;
        private readonly ICustomerService _customers;
        private readonly UserManager<ApplicationUser> _userManager;

        public RentalController(IRentalService rentals, ICustomerService customers,
                                UserManager<ApplicationUser> userManager)
        {
            _rentals = rentals;
            _customers = customers;
            _userManager = userManager;
        }

        // II.4 : Mes locations, pour tout utilisateur connecté.
        // On ne lit jamais un customerId dans l'URL : il vient de l'utilisateur connecté.
        [Authorize]
        public async Task<IActionResult> MesLocations()
        {
            ApplicationUser? user = await _userManager.GetUserAsync(User);
            List<RentalItemVm> rentals = user?.CustomerId == null
                ? new List<RentalItemVm>()
                : await _rentals.GetRentalHistoryAsync(user.CustomerId.Value);
            return View(rentals);
        }

        // Page de démonstration des requêtes 9 à 12 de I.5
        [Authorize(Roles = IdentitySeeder.AdminRole)]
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
        [Authorize(Roles = IdentitySeeder.AdminRole)]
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
