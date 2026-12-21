namespace MovieRental.Controllers;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Repositories;

public class GenreController : Controller
{
    private readonly IGenericRepository<Genre> _genres;
    private readonly IUnitOfWork _unitOfWork;

    public GenreController(IGenericRepository<Genre> genres, IUnitOfWork unitOfWork)
    {
        _genres = genres;
        _unitOfWork = unitOfWork;
    }

    // I.2 : la liste des genres passe par le repository générique
    public async Task<IActionResult> Index()
    {
        return View(await _genres.GetAllAsync());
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

        await _genres.AddAsync(genre);          // préparer l'ajout
        await _unitOfWork.SaveCatalogAsync();   // enregistrer (Q2)

        return RedirectToAction(nameof(Index));
    }
}
