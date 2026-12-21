using MovieRental.Data;

namespace MovieRental.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly CatalogDbContext _catalog;
        private readonly RentalDbContext _rental;

        // Scoped : pendant une requête, ce sont les mêmes contextes que ceux des repositories,
        // donc les mêmes changements en attente
        public UnitOfWork(CatalogDbContext catalog, RentalDbContext rental)
        {
            _catalog = catalog;
            _rental = rental;
        }

        public Task<int> SaveCatalogAsync()
            => _catalog.SaveChangesAsync();

        public Task<int> SaveRentalAsync()
            => _rental.SaveChangesAsync();
    }
}
