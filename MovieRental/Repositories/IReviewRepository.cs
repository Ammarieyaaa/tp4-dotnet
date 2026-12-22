using MovieRental.Models;

namespace MovieRental.Repositories
{
    // Q3 : n'hérite pas de IGenericRepository<T>, car le générique repose sur
    // EF Core (DbContext, DbSet, SaveChanges) alors que les avis sont dans MongoDB
    public interface IReviewRepository
    {
        Task<List<Review>> GetByMovieAsync(int movieId);
        Task AddAsync(Review review);
    }
}
