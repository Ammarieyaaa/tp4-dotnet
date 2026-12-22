namespace MovieRental.ViewModels
{
    // Requête 5 : seulement ce qu'on affiche, sans exposer l'entité Movie
    public class MovieListItemVm
    {
        public string Name { get; set; } = "";
        public string GenreName { get; set; } = "";
        public bool IsAvailable { get; set; }
    }
}
