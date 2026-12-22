using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Controllers
{
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public class MovieCustomerController : Controller
    {
        private static List<Customer> customers = new List<Customer>
        {
            new Customer { Id = 1, Name = "Customer 1" },
            new Customer { Id = 2, Name = "Customer 2" },
            new Customer { Id = 3, Name = "Customer 3" }
        };

        // GET /MovieCustomer
        public IActionResult Index()
        {

            Movie movie = new Movie
            {
                Id = 1,
                Name = "Movie 1"
            };

            var viewModel = new MovieCustomerViewModel
            {
                Movie = movie,
                Customers = customers
            };

            return View(viewModel);
        }

        // GET /MovieCustomer/CustomerDetails/2
        public IActionResult CustomerDetails(int id)
        {
            //chercher le premier client dont l'Id correspond, ou null s'il n'y en a pas
            Customer? customer = customers.FirstOrDefault(c => c.Id == id);

            if (customer == null)
            {
                return Content("Client introuvable");
            }

            return Content(customer.Name);
        }
    }
}