namespace MovieRental.Models
{
    public class Rental
    {
        public int Id { get; set; }

        // Référence logique vers Movie : le film est dans une autre base, donc pas de navigation
        public int MovieId { get; set; }

        public int CustomerId { get; set; }
        public Customer? Customer { get; set; }

        public DateTime RentedAt { get; set; }
    }
}
