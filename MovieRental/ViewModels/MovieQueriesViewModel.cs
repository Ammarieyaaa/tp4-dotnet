using MovieRental.Models;

namespace MovieRental.ViewModels
{
    // Page « Requêtes LINQ » : le résultat de chaque requête de I.4
    public class MovieQueriesViewModel
    {
        public string? GenreName { get; set; }
        public Guid? GenreId { get; set; }
        public List<Genre> Genres { get; set; } = new List<Genre>();

        public List<Movie> ByGenreName { get; set; } = new List<Movie>();   // 1
        public List<Movie> AllSorted { get; set; } = new List<Movie>();     // 2
        public List<Movie> ByGenreId { get; set; } = new List<Movie>();     // 3

        // I.5
        public List<MovieListItemVm> MovieList { get; set; } = new List<MovieListItemVm>();   // 5
        public List<GenreCountVm> CountByGenre { get; set; } = new List<GenreCountVm>();       // 6
        public string? Keyword { get; set; }                                                   // 7
        public Guid? SearchGenreId { get; set; }
        public bool OnlyAvailable { get; set; }
        public List<MovieListItemVm> SearchResults { get; set; } = new List<MovieListItemVm>();
        public List<(string GenreName, bool CanDelete)> CanDeleteByGenre { get; set; } = new();  // 8
    }
}
