using MovieRental.Data;
using Microsoft.EntityFrameworkCore;
using MovieRental.Services;
using MovieRental.Repositories;
using MovieRental.Models;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Enregistre le DbContext : il sera injecté automatiquement dans les contrôleurs
builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection2")));

// II.1 (Q6) : Identity a son propre contexte et sa propre base (IdentityDb_TP4)
builder.Services.AddDbContext<AppIdentityDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("IdentityConnection")));

builder.Services.AddDefaultIdentity<ApplicationUser>(o => o.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppIdentityDbContext>();

builder.Services.AddRazorPages();

// Politique de mot de passe : 8 caractères minimum, au moins un chiffre et une majuscule
builder.Services.Configure<IdentityOptions>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
});

// MongoDB : un seul MongoClient pour toute l'application (conseillé par le driver)
builder.Services.AddSingleton<IReviewRepository, ReviewRepository>();
builder.Services.AddSingleton<ReviewService>();

// Scoped comme les repositories et le Unit of Work qu'il utilise : un par requête
builder.Services.AddScoped<IRentalService, RentalService>();

// I.2 : repository générique.
// La ligne de l'énoncé provoquait une InvalidOperationException (Q1) :
// builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
// On indique donc pour chaque entité le contexte (la base) où se trouve sa table.
builder.Services.AddScoped<IGenericRepository<Genre>, GenericRepository<CatalogDbContext, Genre>>();
builder.Services.AddScoped<IGenericRepository<Movie>, GenericRepository<CatalogDbContext, Movie>>();
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<IGenericRepository<MembershipType>, GenericRepository<RentalDbContext, MembershipType>>();
builder.Services.AddScoped<IGenericRepository<Customer>, GenericRepository<RentalDbContext, Customer>>();
builder.Services.AddScoped<IGenericRepository<Rental>, GenericRepository<RentalDbContext, Rental>>();

// Q2 : le Unit of Work enregistre les changements (SaveChangesAsync)
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// I.4 : services (Controller -> Service -> Repository)
// Q5 : Scoped, comme les repositories et le DbContext dont il dépend.
// En Singleton, le service garderait pour toujours le DbContext de la première requête
// (captive dependency) : refusé au démarrage en Development, erreurs en parallèle sinon.
// builder.Services.AddSingleton<IMovieService, MovieService>();
builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();

var app = builder.Build();

// II.3 : rôles Admin et Customer + compte administrateur, créés s'ils sont absents.
// Les services d'Identity sont Scoped : on crée un scope pour les obtenir au démarrage.
using (var scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// D'abord savoir QUI est l'utilisateur (cookie), ensuite vérifier ses DROITS
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

//conventional routing
/*app.MapControllerRoute(
    name: "released",
    pattern: "Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}",
    defaults: new {controller = "Movie" , action = "ByRelease" }
    );*/

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Pages Razor d'Identity (inscription, connexion, déconnexion)
app.MapRazorPages();

//app.MapControllers();

app.Run();

