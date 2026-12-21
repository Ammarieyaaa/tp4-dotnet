using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers
{
    public class MovieController : Controller
    {
        private readonly CatalogDbContext _db;
        private readonly RentalDbContext _rentalDb;
        private readonly RentalService _rentalService;
        private readonly ReviewService _reviews;

        public MovieController(CatalogDbContext db, RentalDbContext rentalDb,
                               RentalService rentalService, ReviewService reviews)
        {
            _db = db;
            _rentalDb = rentalDb;
            _rentalService = rentalService;
            _reviews = reviews;
        }

        [Route("Movie")]
        [Route("Movie/Index")]
        public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
        {
            if (pageSize < 1 || pageSize > 50)
            {
                pageSize = 5;
            }

            IQueryable<Movie> query = _db.Movies
                .Include(m => m.Genre)
                .AsNoTracking();

            query = sortOrder switch
            {
                "id_desc" => query.OrderByDescending(m => m.Id),
                "name" => query.OrderBy(m => m.Name),
                "name_desc" => query.OrderByDescending(m => m.Name),
                "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
                "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
                _ => query.OrderBy(m => m.Id)
            };

            int totalMovies = await query.CountAsync();
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalMovies / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var movies = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewData["CurrentSort"] = sortOrder;
            ViewData["IdSort"] = string.IsNullOrEmpty(sortOrder) ? "id_desc" : "";
            ViewData["NameSort"] = sortOrder == "name" ? "name_desc" : "name";
            ViewData["GenreSort"] = sortOrder == "genre" ? "genre_desc" : "genre";
            ViewData["Page"] = page;
            ViewData["PageSize"] = pageSize;
            ViewData["TotalPages"] = totalPages;

            return View(movies);
        }

        [Route("Movie/Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            Movie? movie = await _db.Movies
                .Include(m => m.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return NotFound();
            }

            // Le film vient de SQL Server, ses avis et sa note moyenne de MongoDB
            var model = new MovieDetailsViewModel
            {
                Movie = movie,
                Reviews = await _reviews.GetByMovieAsync(id),
                AverageRating = await _reviews.GetAverageRatingAsync(id),
                Customers = await _rentalDb.Customers
                    .AsNoTracking()
                    .OrderBy(c => c.Name)
                    .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
                    .ToListAsync()
            };

            return View(model);
        }

        // POST /Movie/Rent/3 : louer le film pour le client choisi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rent(int id, int customerId)
        {
            string? error = await _rentalService.RentAsync(id, customerId);

            // TempData garde le message jusqu'à la requête suivante (après la redirection)
            if (error != null)
            {
                TempData["Error"] = error;
            }
            else
            {
                TempData["Success"] = "Film loué.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST /Movie/AddReview/3 : enregistrer un avis dans MongoDB
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(int id, int rating, string? comment, string? tags, bool spoiler, string? language)
        {
            if (rating < 1 || rating > 5)
            {
                TempData["Error"] = "La note doit être entre 1 et 5.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var review = new Review
            {
                MovieId = id,
                Rating = rating,
                Comment = comment ?? "",
                // "suspense, culte" devient ["suspense", "culte"]
                Tags = (tags ?? "")
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList(),
                // Champs facultatifs : enregistrés seulement s'ils sont renseignés
                Spoiler = spoiler ? true : null,
                Language = string.IsNullOrWhiteSpace(language) ? null : language
            };

            await _reviews.AddAsync(review);
            TempData["Success"] = "Avis ajouté.";
            return RedirectToAction(nameof(Details), new { id });
        }

        public IActionResult Create()
        {
            ViewData["GenreId"] = new SelectList(_db.Genres, "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
        {
            if (!ModelState.IsValid)
            {
                ViewData["GenreId"] = new SelectList(_db.Genres, "Id", "Name", movie.GenreId);
                return View(movie);
            }

            // Pas saisi par l'utilisateur : un nouveau film est toujours disponible
            movie.IsAvailable = true;

            _db.Movies.Add(movie);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            Movie? movie = await _db.Movies.FindAsync(id);

            if (movie == null)
            {
                return NotFound();
            }

            ViewData["GenreId"] = new SelectList(_db.Genres, "Id", "Name", movie.GenreId);
            return View(movie);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie movie)
        {
            if (id != movie.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewData["GenreId"] = new SelectList(_db.Genres, "Id", "Name", movie.GenreId);
                return View(movie);
            }

            // On recharge le film et on ne change que les champs du formulaire.
            // Avec Update(movie), IsAvailable reprendrait sa valeur par défaut (true)
            // et un film loué redeviendrait disponible.
            Movie? existing = await _db.Movies.FindAsync(id);
            if (existing == null)
            {
                return NotFound();
            }

            existing.Name = movie.Name;
            existing.GenreId = movie.GenreId;
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            Movie? movie = await _db.Movies
                .Include(m => m.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return NotFound();
            }

            return View(movie);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Movie? movie = await _db.Movies.FindAsync(id);

            if (movie != null)
            {
                _db.Movies.Remove(movie);
                await _db.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        [Route("Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}")]
        public IActionResult ByRelease(int? month, int year)
        {
            if (month == null)
            {
                return Content("Year: " + year);
            }
            return Content("Year: " + year + " Month: " + month);
        }
    }
}