using MovieRental.Models;
using Microsoft.EntityFrameworkCore;

namespace MovieRental.Data
{
    public class RentalDbContext : DbContext
    {
        public RentalDbContext(DbContextOptions<RentalDbContext> options) : base(options) { }

        public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Rental> Rentals => Set<Rental>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("rental");

            // Un type d'abonnement a plusieurs clients.
            // Restrict : on ne peut pas supprimer un type d'abonnement encore utilisé par des clients.
            modelBuilder.Entity<Customer>()
                .HasOne(c => c.MembershipType)
                .WithMany()
                .HasForeignKey(c => c.MembershipTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            // Un client a plusieurs locations.
            // Restrict : supprimer un client ne doit pas effacer l'historique de ses locations.
            modelBuilder.Entity<Rental>()
                .HasOne(r => r.Customer)
                .WithMany(c => c.Rentals)
                .HasForeignKey(r => r.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Seed : chaque contexte sème ses propres tables
            modelBuilder.Entity<MembershipType>().HasData(
                new MembershipType { Id = 1, Name = "Standard", DiscountPercent = 0 },
                new MembershipType { Id = 2, Name = "Premium", DiscountPercent = 10 },
                new MembershipType { Id = 3, Name = "Gold", DiscountPercent = 20 });

            // On ne renseigne que la clé étrangère MembershipTypeId, jamais la navigation MembershipType
            modelBuilder.Entity<Customer>().HasData(
                new Customer { Id = 1, Name = "Amal Ben Salah", Email = "amal@example.com", MembershipTypeId = 2 },
                new Customer { Id = 2, Name = "Youssef Trabelsi", Email = "youssef@example.com", MembershipTypeId = 1 });
        }
    }
}
