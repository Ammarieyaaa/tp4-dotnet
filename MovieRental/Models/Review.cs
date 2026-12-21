using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MovieRental.Models
{
    // Un avis est un document MongoDB : sa structure peut varier d'un avis à l'autre
    public class Review
    {
        [BsonId]
        public ObjectId Id { get; set; }
        public int MovieId { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; } = string.Empty;
        public List<string> Tags { get; set; } = new List<string>();

        // Champs facultatifs : absents du document quand ils ne sont pas renseignés
        [BsonIgnoreIfNull]
        public bool? Spoiler { get; set; }

        [BsonIgnoreIfNull]
        public string? Language { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
