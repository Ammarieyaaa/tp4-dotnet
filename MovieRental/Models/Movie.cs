using System.ComponentModel.DataAnnotations;

namespace MovieRental.Models
{
    public class Movie
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom du film est obligatoire.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre 2 et 100 caractères.")]
        [Display(Name = "Nom")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Genre")]
        public Guid GenreId { get; set; }
        public Genre? Genre { get; set; }

        public bool IsAvailable { get; set; } = true;

        // Q10 : jeton de concurrence. SQL Server change sa valeur à chaque modification de la ligne.
        // EF Core ajoute « WHERE RowVersion = <valeur lue> » à chaque UPDATE du film :
        // si quelqu'un a modifié le film entre-temps, aucune ligne n'est touchée
        // et EF Core lève DbUpdateConcurrencyException.
        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
