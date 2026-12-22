using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers
{
    // Le contrôleur ne référence plus aucun DbContext : il passe par les services (I.4)
    public class MovieController : Controller
    {
        private readonly IMovieService _movies;
        private readonly ICustomerService _customers;
        private readonly RentalService _rentalService;
        private readonly ReviewService _reviews;

        public MovieController(IMovieService movies, ICustomerService customers,
                               RentalService rentalService, ReviewService reviews)
        {
            _movies = movies;
            _customers = customers;
            _rentalService = rentalService;
            _reviews = reviews;
        }

        // genreId choisi : requête n°4 (films disponibles du genre, triés et paginés)
        [Route("Movie")]
        [Route("Movie/Index")]
        public async Task<IActionResult> Index(string? sortOrder, Guid? genreId, int page = 1, int pageSize = 5)
        {
            PagedResult<Movie> result = genreId.HasValue
                ? await _movies.GetAvailableByGenreAsync(genreId.Value, sortOrder, page, pageSize)
                : await _movies.GetPageAsync(sortOrder, page, pageSize);

            ViewData["CurrentSort"] = sortOrder;
            ViewData["IdSort"] = string.IsNullOrEmpty(sortOrder) ? "id_desc" : "";
            ViewData["NameSort"] = sortOrder == "name" ? "name_desc" : "name";
            ViewData["GenreSort"] = sortOrder == "genre" ? "genre_desc" : "genre";
            ViewData["Page"] = result.Page;
            ViewData["PageSize"] = result.PageSize;
            ViewData["TotalPages"] = result.TotalPages;
            ViewData["GenreId"] = genreId;
            ViewData["Genres"] = new SelectList(await _movies.GetGenresAsync(), "Id", "Name", genreId);

            return View(result.Items);
        }

        // Page de démonstration des requêtes 1 à 3 de I.4
        public async Task<IActionResult> Requetes(string? genreName, Guid? genreId)
        {
            List<Genre> genres = await _movies.GetGenresAsync();
            genreName ??= genres.FirstOrDefault()?.Name;
            genreId ??= genres.FirstOrDefault()?.Id;

            var model = new MovieQueriesViewModel
            {
                GenreName = genreName,
                GenreId = genreId,
                Genres = genres,
                ByGenreName = genreName == null ? new List<Movie>() : await _movies.GetByGenreNameAsync(genreName),
                AllSorted = await _movies.GetAllSortedAsync(),
                ByGenreId = genreId == null ? new List<Movie>() : await _movies.GetByGenreIdAsync(genreId.Value)
            };

            return View(model);
        }

        [Route("Movie/Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            Movie? movie = await _movies.GetDetailsAsync(id);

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
                Customers = (await _customers.GetAllAsync())
                    .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
                    .ToList()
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

        public async Task<IActionResult> Create()
        {
            ViewData["GenreId"] = new SelectList(await _movies.GetGenresAsync(), "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
        {
            if (!ModelState.IsValid)
            {
                ViewData["GenreId"] = new SelectList(await _movies.GetGenresAsync(), "Id", "Name", movie.GenreId);
                return View(movie);
            }

            await _movies.CreateAsync(movie);
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            Movie? movie = await _movies.GetDetailsAsync(id);

            if (movie == null)
            {
                return NotFound();
            }

            ViewData["GenreId"] = new SelectList(await _movies.GetGenresAsync(), "Id", "Name", movie.GenreId);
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
                ViewData["GenreId"] = new SelectList(await _movies.GetGenresAsync(), "Id", "Name", movie.GenreId);
                return View(movie);
            }

            if (!await _movies.UpdateAsync(id, movie.Name, movie.GenreId))
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            Movie? movie = await _movies.GetDetailsAsync(id);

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
            await _movies.DeleteAsync(id);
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