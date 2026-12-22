using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers
{
    // Le contrôleur ne référence plus aucun DbContext : il passe par les services (I.4)
    // II.4 : catalogue public ; louer et donner un avis demandent d'être connecté ;
    // créer, modifier, supprimer un film et les pages de requêtes sont réservés à l'administrateur.
    public class MovieController : Controller
    {
        private readonly IMovieService _movies;
        private readonly ICustomerService _customers;
        private readonly IRentalService _rentalService;
        private readonly ReviewService _reviews;

        public MovieController(IMovieService movies, ICustomerService customers,
                               IRentalService rentalService, ReviewService reviews)
        {
            _movies = movies;
            _customers = customers;
            _rentalService = rentalService;
            _reviews = reviews;
        }

        // genreId choisi : requête n°4 (films disponibles du genre, triés et paginés)
        [AllowAnonymous]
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

        // Page de démonstration des requêtes 1 à 3 (I.4) et 5 à 8 (I.5)
        [Authorize(Roles = IdentitySeeder.AdminRole)]
        public async Task<IActionResult> Requetes(string? genreName, Guid? genreId,
                                                  string? keyword, Guid? searchGenreId, bool onlyAvailable = false)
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
                ByGenreId = genreId == null ? new List<Movie>() : await _movies.GetByGenreIdAsync(genreId.Value),

                MovieList = await _movies.GetMovieListAsync(),
                CountByGenre = await _movies.GetMovieCountByGenreAsync(),
                Keyword = keyword,
                SearchGenreId = searchGenreId,
                OnlyAvailable = onlyAvailable,
                SearchResults = await _movies.SearchAsync(keyword, searchGenreId, onlyAvailable)
            };

            foreach (Genre g in genres)
            {
                model.CanDeleteByGenre.Add((g.Name, await _movies.CanDeleteGenreAsync(g.Id)));
            }

            return View(model);
        }

        // I.5 : SQL de la requête 4 (ToQueryString) et version avec ToList() trop tôt
        [Authorize(Roles = IdentitySeeder.AdminRole)]
        public async Task<IActionResult> Sql(Guid? genreId, string? sortOrder = "name", int page = 1, int pageSize = 2)
        {
            List<Genre> genres = await _movies.GetGenresAsync();
            Guid id = genreId ?? genres.First().Id;

            ViewData["Genres"] = new SelectList(genres, "Id", "Name", id);
            ViewData["SortOrder"] = sortOrder;
            ViewData["Page"] = page;
            ViewData["PageSize"] = pageSize;
            ViewData["SqlGood"] = _movies.GetAvailableByGenreSql(id, sortOrder, page, pageSize);
            ViewData["SqlBad"] = _movies.GetTooEarlySql();
            ViewData["ResultGood"] = (await _movies.GetAvailableByGenreAsync(id, sortOrder, page, pageSize)).Items;
            ViewData["ResultBad"] = await _movies.GetAvailableByGenreTooEarlyAsync(id, sortOrder, page, pageSize);

            return View();
        }

        [AllowAnonymous]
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
        [Authorize]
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
        [Authorize]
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

        [Authorize(Roles = IdentitySeeder.AdminRole)]
        public async Task<IActionResult> Create()
        {
            ViewData["GenreId"] = new SelectList(await _movies.GetGenresAsync(), "Id", "Name");
            return View();
        }

        [Authorize(Roles = IdentitySeeder.AdminRole)]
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

        [Authorize(Roles = IdentitySeeder.AdminRole)]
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

        [Authorize(Roles = IdentitySeeder.AdminRole)]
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

        [Authorize(Roles = IdentitySeeder.AdminRole)]
        public async Task<IActionResult> Delete(int id)
        {
            Movie? movie = await _movies.GetDetailsAsync(id);

            if (movie == null)
            {
                return NotFound();
            }

            return View(movie);
        }

        [Authorize(Roles = IdentitySeeder.AdminRole)]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _movies.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }

        [AllowAnonymous]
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