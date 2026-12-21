namespace MovieRental.ViewModels
{
    // Une ligne de la liste des clients : seulement les colonnes affichées
    public class CustomerListItemViewModel
    {
        public string Name { get; set; } = "";
        public string? Email { get; set; }
        public string MembershipName { get; set; } = "";
        public int DiscountPercent { get; set; }
    }
}
