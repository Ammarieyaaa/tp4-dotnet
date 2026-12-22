namespace MovieRental.ViewModels
{
    // Requête 6 : nombre de films par genre
    public class GenreCountVm
    {
        public string GenreName { get; set; } = "";
        public int MovieCount { get; set; }
    }

    // Requêtes 9 et I.6 : une location avec le titre du film (qui vient de l'autre base)
    public class RentalItemVm
    {
        public int RentalId { get; set; }
        public int MovieId { get; set; }
        public string MovieTitle { get; set; } = "";
        public DateTime RentedAt { get; set; }
    }

    // Q11 : détails d'une location
    public class RentalDetailsVm
    {
        public int RentalId { get; set; }
        public string MovieTitle { get; set; } = "";
        public DateTime RentedAt { get; set; }
        public string CustomerName { get; set; } = "";
        public string CustomerEmail { get; set; } = "";
    }

    // Requête 10 : un film et son nombre de locations
    public class MovieRentalCountVm
    {
        public int MovieId { get; set; }
        public string MovieTitle { get; set; } = "";
        public int RentalCount { get; set; }
    }
}
