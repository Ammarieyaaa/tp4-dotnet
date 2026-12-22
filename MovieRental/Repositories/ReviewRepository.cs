using MongoDB.Driver;
using MovieRental.Models;

namespace MovieRental.Repositories
{
    // Seule classe qui parle à MongoDB (collection "Reviews")
    public class ReviewRepository : IReviewRepository
    {
        private readonly IMongoCollection<Review> _reviews;

        public ReviewRepository(IConfiguration config)
        {
            var client = new MongoClient(config["MongoDb:ConnectionString"]);
            var database = client.GetDatabase(config["MongoDb:DatabaseName"]);
            _reviews = database.GetCollection<Review>("Reviews");
        }

        public async Task<List<Review>> GetByMovieAsync(int movieId)
            => await _reviews.Find(r => r.MovieId == movieId).ToListAsync();

        // MongoDB enregistre tout de suite : pas de SaveChanges ni de Unit of Work
        public async Task AddAsync(Review review)
            => await _reviews.InsertOneAsync(review);
    }
}
