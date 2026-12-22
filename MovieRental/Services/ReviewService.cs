using MovieRental.Models;
using MovieRental.Repositories;

namespace MovieRental.Services
{
    // Le service ne touche plus MongoDB : il passe par le repository
    // et garde la règle métier (la note moyenne)
    public class ReviewService
    {
        private readonly IReviewRepository _reviews;

        public ReviewService(IReviewRepository reviews)
        {
            _reviews = reviews;
        }

        public Task<List<Review>> GetByMovieAsync(int movieId)
            => _reviews.GetByMovieAsync(movieId);

        public Task AddAsync(Review review)
            => _reviews.AddAsync(review);

        public async Task<double?> GetAverageRatingAsync(int movieId)
        {
            var reviews = await _reviews.GetByMovieAsync(movieId);
            if (reviews.Count == 0)
            {
                return null;
            }
            return reviews.Average(r => r.Rating);
        }
    }
}
