using Microsoft.AspNetCore.Identity;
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
        private readonly UserManager<ApplicationUser> _userManager;

        // Type d'abonnement donné à un nouveau client : Standard (Id 1, créé par HasData)
        private const int StandardMembershipId = 1;

        public CustomerService(IGenericRepository<Customer> customers,
                               IGenericRepository<MembershipType> memberships,
                               IUnitOfWork unitOfWork,
                               UserManager<ApplicationUser> userManager)
        {
            _customers = customers;
            _memberships = memberships;
            _unitOfWork = unitOfWork;
            _userManager = userManager;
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
    
        // Q8 : deux écritures dans deux bases différentes, sans transaction commune.
        // Création paresseuse : si l'utilisateur a déjà son Customer, on le renvoie ;
        // sinon on le crée maintenant. Appelée à l'inscription ET à la location :
        // si la création échoue à l'inscription, elle sera refaite à la première location.
        public async Task<int> GetOrCreateCustomerIdAsync(ApplicationUser user)
        {
            if (user.CustomerId.HasValue)
                return user.CustomerId.Value;

            // Écriture 1 : le Customer dans RentalDb_TP4
            var customer = new Customer
            {
                Name = user.Email ?? user.UserName ?? "",
                Email = user.Email,
                MembershipTypeId = StandardMembershipId
            };
            await _customers.AddAsync(customer);
            await _unitOfWork.SaveRentalAsync();

            // Écriture 2 : son Id dans AspNetUsers (IdentityDb_TP4)
            user.CustomerId = customer.Id;
            IdentityResult result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                // Le lien n'a pas pu être enregistré : on retire le Customer créé
                // pour ne pas laisser un client sans utilisateur
                user.CustomerId = null;
                _customers.Remove(customer);
                await _unitOfWork.SaveRentalAsync();
                throw new InvalidOperationException("Impossible de lier le client à l'utilisateur : "
                    + string.Join(", ", result.Errors.Select(e => e.Description)));
            }

            return customer.Id;
        }
    }
}
