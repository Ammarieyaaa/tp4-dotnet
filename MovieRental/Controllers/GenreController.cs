namespace MovieRental.Controllers;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;

public class GenreController : Controller
{
    private readonly IMovieService _movies;

    public GenreController(IMovieService movies)
    {
        _movies = movies;
    }

    // I.4 : Controller -> Service -> Repository (plus de repository dans le contrôleur)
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
}
