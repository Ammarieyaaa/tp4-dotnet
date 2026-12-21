using System.Linq.Expressions;

namespace MovieRental.Repositories
{
    // Le contrat commun à tous les repositories : les opérations de base sur une table
    public interface IGenericRepository<T> where T : class
    {
        Task<List<T>> GetAllAsync();

        Task<T?> GetByIdAsync(object id);

        Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);

        Task AddAsync(T entity);

        void Update(T entity);

        void Remove(T entity);
    }
}
