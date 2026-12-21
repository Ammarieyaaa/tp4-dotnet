using MovieRental.Data;
using MovieRental.Models;
using MovieRental.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MovieRental.Controllers
{
    public class CustomerController : Controller
    {
        private readonly RentalDbContext _db;

        public CustomerController(RentalDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            // Solution 1 : Include. Charge les clients entiers et leur type d'abonnement entier.
            var includeQuery = _db.Customers
                .AsNoTracking()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name);

            // Solution 2 : Select vers un ViewModel. Ne lit que les 4 colonnes affichées.
            var selectQuery = _db.Customers
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CustomerListItemViewModel
                {
                    Name = c.Name,
                    Email = c.Email,
                    MembershipName = c.MembershipType!.Name,
                    DiscountPercent = c.MembershipType.DiscountPercent
                });

            // La page affiche la solution 2 ; la solution 1 sert à comparer le SQL
            var model = new CustomerIndexViewModel
            {
                Customers = await selectQuery.ToListAsync(),
                SqlInclude = includeQuery.ToQueryString(),
                SqlSelect = selectQuery.ToQueryString()
            };

            return View(model);
        }

        public IActionResult Create()
        {
            LoadMemberships();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer c)
        {
            if (!ModelState.IsValid)
            {
                LoadMemberships();

                // Toutes les erreurs de liaison et de validation, à plat
                ViewBag.Errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                return View(c);
            }

            _db.Customers.Add(c);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private void LoadMemberships()
        {
            ViewBag.Memberships = _db.MembershipTypes
                .AsNoTracking()
                .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
                .ToList();
        }
    }
}
