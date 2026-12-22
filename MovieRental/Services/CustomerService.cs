using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services
{
    public class CustomerService : ICustomerService
    {
        private readonly IGenericRepository<Customer> _customers;
        private readonly IGenericRepository<MembershipType> _memberships;
        private readonly IUnitOfWork _unitOfWork;

        public CustomerService(IGenericRepository<Customer> customers,
                               IGenericRepository<MembershipType> memberships,
                               IUnitOfWork unitOfWork)
        {
            _customers = customers;
            _memberships = memberships;
            _unitOfWork = unitOfWork;
        }

        public async Task<CustomerIndexViewModel> GetIndexAsync()
        {
            // Solution 1 : Include. Charge les clients entiers et leur type d'abonnement entier.
            var includeQuery = _customers.Query()
                .AsNoTracking()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name);

            // Solution 2 : Select vers un ViewModel. Ne lit que les 4 colonnes affichées.
            var selectQuery = _customers.Query()
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CustomerListItemViewModel
                {
                    Name = c.Name,
                    Email = c.Email,
                    MembershipName = c.MembershipType!.Name,
                    DiscountPercent = c.MembershipType.DiscountPercent
                });

            // La page affiche la solution 2 ; la solution 1 sert à comparer le SQL
            return new CustomerIndexViewModel
            {
                Customers = await selectQuery.ToListAsync(),
                SqlInclude = includeQuery.ToQueryString(),
                SqlSelect = selectQuery.ToQueryString()
            };
        }

        public async Task<List<Customer>> GetAllAsync()
        {
            return await _customers.Query()
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        public async Task<List<MembershipType>> GetMembershipTypesAsync()
        {
            return await _memberships.Query()
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task CreateAsync(Customer customer)
        {
            await _customers.AddAsync(customer);
            await _unitOfWork.SaveRentalAsync();
        }
    }
}
