namespace MovieRental.ViewModels
{
    // La page des clients : la liste, plus le SQL généré par les deux solutions
    public class CustomerIndexViewModel
    {
        public List<CustomerListItemViewModel> Customers { get; set; } = new List<CustomerListItemViewModel>();
        public string SqlInclude { get; set; } = "";
        public string SqlSelect { get; set; } = "";
    }
}
