namespace MovieRental.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Data;
using MovieRental.Services;

// II.4 : créer et supprimer un genre est réservé à l'administrateur ; la liste reste publique.
[Authorize(Roles = IdentitySeeder.AdminRole)]
public class GenreController : Controller
{
    private readonly IMovieService _movies;

    public GenreController(IMovieService movies)
    {
        _movies = movies;
    }

    // I.4 : Controller -> Service -> Repository (plus de repository dans le contrôleur)
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        return View(await _movies.GetGenresAsync());
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid)
        {
            return View(genre);
        }

        // Le service ajoute le genre et appelle le Unit of Work (Q2)
        await _movies.AddGenreAsync(genre);

        return RedirectToAction(nameof(Index));
    }

    // Suppression d'un genre : refusée s'il contient encore des films (requête 8)
    public async Task<IActionResult> Delete(Guid id)
    {
        Genre? genre = await _movies.GetGenreAsync(id);
        if (genre == null)
        {
            return NotFound();
        }

        ViewBag.CanDelete = await _movies.CanDeleteGenreAsync(id);
        return View(genre);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
    {
        if (!await _movies.DeleteGenreAsync(id))
        {
            TempData["Error"] = "Ce genre contient encore des films : suppression impossible.";
        }

        return RedirectToAction(nameof(Index));
    }
}
