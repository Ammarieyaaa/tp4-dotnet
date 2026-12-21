using MovieRental.Models;
using MongoDB.Driver;

namespace MovieRental.Services
{
    public class ReviewService
    {
        private readonly IMongoCollection<Review> _reviews;

        public ReviewService(IConfiguration config)
        {
            var client = new MongoClient(config["MongoDb:ConnectionString"]);
            var database = client.GetDatabase(config["MongoDb:DatabaseName"]);
            _reviews = database.GetCollection<Review>("Reviews");
        }

        public async Task<List<Review>> GetByMovieAsync(int movieId)
            => await _reviews.Find(r => r.MovieId == movieId).ToListAsync();

        public async Task AddAsync(Review review)
            => await _reviews.InsertOneAsync(review);

        public async Task<double?> GetAverageRatingAsync(int movieId)
        {
            var reviews = await GetByMovieAsync(movieId);
            if (reviews.Count == 0)
            {
                return null;
            }
            return reviews.Average(r => r.Rating);
        }
    }
}