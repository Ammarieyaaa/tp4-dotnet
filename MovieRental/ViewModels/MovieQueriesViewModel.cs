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
    }
}
