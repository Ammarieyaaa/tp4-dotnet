using MovieRental.Models;

namespace MovieRental.ViewModels
{
    // La page Détails réunit deux sources : le film (SQL Server, catalogue) et les avis (MongoDB)
    public class MovieDetailsViewModel
    {
        public Movie Movie { get; set; } = null!;
        public List<Review> Reviews { get; set; } = new List<Review>();
        public double? AverageRating { get; set; }
    }
}
