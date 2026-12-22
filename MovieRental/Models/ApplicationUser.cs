using Microsoft.AspNetCore.Identity;

namespace MovieRental.Models
{
    // Utilisateur de l'application : IdentityUser (e-mail, mot de passe haché...) + nos champs
    public class ApplicationUser : IdentityUser
    {
        public string? City { get; set; }

        // Id du Customer dans RentalDb_TP4.
        // Simple valeur, sans clé étrangère : Identity est dans une autre base (IdentityDb_TP4),
        // et SQL Server ne peut pas vérifier une clé étrangère entre deux bases.
        public int? CustomerId { get; set; }
    }
}
