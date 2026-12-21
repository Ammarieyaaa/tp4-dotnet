using MovieRental.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MovieRental.ViewModels
{
    // La page Détails réunit trois sources : le film (SQL Server, catalogue),
    // les clients pour la location (SQL Server, location) et les avis (MongoDB)
    public class MovieDetailsViewModel
    {
        public Movie Movie { get; set; } = null!;
        public List<Review> Reviews { get; set; } = new List<Review>();
        public double? AverageRating { get; set; }
        public List<SelectListItem> Customers { get; set; } = new List<SelectListItem>();
    }
}
