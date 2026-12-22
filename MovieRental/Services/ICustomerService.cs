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
    }
}
