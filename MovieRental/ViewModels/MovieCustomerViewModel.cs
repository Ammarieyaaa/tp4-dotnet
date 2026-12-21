using MovieRental.Models;
namespace MovieRental.ViewModels
{

    public class MovieCustomerViewModel
    {
    public Movie Movie { get; set; }
    public List<Customer> Customers { get; set; }
    }
}