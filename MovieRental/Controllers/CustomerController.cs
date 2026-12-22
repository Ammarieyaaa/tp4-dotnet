using MovieRental.Models;
using MovieRental.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Data;
using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Services;

namespace MovieRental.Controllers
{
    // II.4 : la liste des clients (noms, e-mails) est réservée à l'administrateur
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public class CustomerController : Controller
    {
        private readonly ICustomerService _customers;

        public CustomerController(ICustomerService customers)
        {
            _customers = customers;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _customers.GetIndexAsync());
        }

        public async Task<IActionResult> Create()
        {
            await LoadMembershipsAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer c)
        {
            if (!ModelState.IsValid)
            {
                await LoadMembershipsAsync();

                // Toutes les erreurs de liaison et de validation, à plat
                ViewBag.Errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                return View(c);
            }

            await _customers.CreateAsync(c);
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadMembershipsAsync()
        {
            ViewBag.Memberships = (await _customers.GetMembershipTypesAsync())
                .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
                .ToList();
        }
    }
}
