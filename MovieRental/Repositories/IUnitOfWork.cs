namespace MovieRental.Repositories
{
    // Q2 : la classe dédiée qui enregistre les changements préparés par les repositories.
    // Le service l'appelle quand toute son opération est prête.
    // Une méthode par base : il n'y a pas de transaction commune aux deux bases.
    public interface IUnitOfWork
    {
        Task<int> SaveCatalogAsync();

        Task<int> SaveRentalAsync();
    }
}
