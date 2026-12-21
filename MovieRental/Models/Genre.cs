namespace MovieRental.Models
{
    public class Genre
    {
        // Guid : les identifiants viennent du fichier Data/Seed/genres.json
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public ICollection<Movie> Movies { get; set; } = new List<Movie>();
    }
}
