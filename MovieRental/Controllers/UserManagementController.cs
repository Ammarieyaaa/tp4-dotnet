using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Controllers
{
    // II.4 : liste des utilisateurs (e-mail, ville), réservée à l'administrateur.
    // UserManager est le service d'Identity qui gère les comptes : on passe par lui,
    // jamais directement par AppIdentityDbContext.
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public class UserManagementController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UserManagementController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            // _userManager.Users est un IQueryable : le Select est traduit en SQL,
            // seules les colonnes Email et City sont lues (jamais le PasswordHash).
            List<UserListItemVm> users = await _userManager.Users
                .OrderBy(u => u.Email)
                .Select(u => new UserListItemVm { Email = u.Email, City = u.City })
                .ToListAsync();
            return View(users);
        }
    }
}
