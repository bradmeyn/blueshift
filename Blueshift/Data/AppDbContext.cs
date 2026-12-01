using Blueshift.Models;
using Microsoft.EntityFrameworkCore;

namespace Blueshift.Data;

public class AppDbContext: DbContext
{

    public AppDbContext(DbContextOptions<AppDbContext> options): base (options){}

    public DbSet<Sale> Sales => Set<Sale>();

}