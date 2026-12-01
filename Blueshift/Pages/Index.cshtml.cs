using Blueshift.Data;
using Blueshift.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Blueshift.Pages;

public class IndexModel(AppDbContext context) : PageModel
{

    public IList<Sale> Sales {get; set;} = [];

    public async Task OnGetAsync()
    {
        // Setting page model properties
        Sales = await context.Sales.ToListAsync();
    }
}
