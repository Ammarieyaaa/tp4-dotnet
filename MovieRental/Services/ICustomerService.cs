using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public interface ICustomerService
    {
        Task<CustomerIndexViewModel> GetIndexAsync();
        Task<List<Customer>> GetAllAsync();
        Task<List<MembershipType>> GetMembershipTypesAsync();
        Task CreateAsync(Customer customer);

        // II.2 : renvoie le Customer de l'utilisateur, et le crée s'il n'existe pas encore
        // (à l'inscription, ou plus tard à la première location si l'inscription n'a pas pu le créer)
        Task<int> GetOrCreateCustomerIdAsync(ApplicationUser user);
    }
}
