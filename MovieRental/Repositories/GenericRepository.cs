using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace MovieRental.Repositories
{
    // Le code des 6 méthodes du contrat, écrit une seule fois pour toutes les tables.
    // TContext dit dans quelle base se trouve la table de T (Q1) :
    // GenericRepository<CatalogDbContext, Genre>, GenericRepository<RentalDbContext, Customer>...
    public class GenericRepository<TContext, T> : IGenericRepository<T>
        where TContext : DbContext
        where T : class
    {
        protected readonly TContext _context;
        protected readonly DbSet<T> _dbSet;

        public GenericRepository(TContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();   // la table qui correspond à T
        }

        public async Task<List<T>> GetAllAsync()
            => await _dbSet.ToListAsync();

        public async Task<T?> GetByIdAsync(object id)
            => await _dbSet.FindAsync(id);

        public async Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate)
            => await _dbSet.Where(predicate).ToListAsync();

        public async Task AddAsync(T entity)
            => await _dbSet.AddAsync(entity);

        public void Update(T entity)
            => _dbSet.Update(entity);

        public void Remove(T entity)
            => _dbSet.Remove(entity);

        public IQueryable<T> Query()
            => _dbSet.AsQueryable();
    }
}
