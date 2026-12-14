using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<Store>(o => o.UseSqlite("Data Source=app.db"));
builder.Services.AddIdentity<Member, IdentityRole>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.SignIn.RequireConfirmedEmail = false;
}).AddEntityFrameworkStores<Store>().AddDefaultTokenProviders();
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
builder.Services.ConfigureApplicationCookie(o => o.LoginPath = "/Home/Login");
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    services.GetRequiredService<Store>().Database.EnsureCreated();
    
}
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("home", "{controller=Home}/{action=Index}/{id?}");
app.Run();

public class Member : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public string Bio { get; set; } = "";
}

public class Entry
{
    public int Id { get; set; }
    public Member Author { get; set; } = null!;
    public string AuthorId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime Published { get; set; } = DateTime.UtcNow;
    
}

public class Store(DbContextOptions<Store> options) : IdentityDbContext<Member>(options)
{
    public DbSet<Entry> Entries => Set<Entry>();
    
}

[Authorize]
public class HomeController(Store db, UserManager<Member> users, SignInManager<Member> auth) : Controller
{
    string Me => users.GetUserId(User)!;

    IActionResult Go(string page = "Index", string? message = null)
    {
        TempData["Message"] = message;
        return RedirectToAction(page);
    }

    IActionResult Error(IdentityResult result, string page)
    {
        return Go(page, string.Join(" ", result.Errors.Select(e => e.Description)));
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Login() => View();

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Login(string login, string password)
    {
        if (!ModelState.IsValid) return Go("Login", "Enter your login and password.");
        var result = await auth.PasswordSignInAsync(login, password, false, true);
        if (result.Succeeded) return Go();
        return Go("Login", result.IsNotAllowed ? "Confirm your email first." :
            result.IsLockedOut ? "Account locked." : "Invalid login or password.");
    }

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Register(string login, [EmailAddress] string email, string password)
    {
        if (!ModelState.IsValid) return Go("Login", "Complete all fields with valid data.");
        var member = new Member { UserName = login, Email = email, DisplayName = login };
        var result = await users.CreateAsync(member, password);
        if (!result.Succeeded) return Error(result, "Login");
        await auth.SignInAsync(member, false);
        return Go();
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await auth.SignOutAsync();
        return Go("Login");
    }

    public async Task<IActionResult> Profile()
    {
        ViewBag.Entries = await db.Entries.Where(x => x.AuthorId == Me)
            .OrderByDescending(x => x.Published).ToListAsync();
        return View(await users.GetUserAsync(User));
    }

    [HttpPost]
    public async Task<IActionResult> SaveProfile(string displayName, string? bio, [EmailAddress] string email)
    {
        if (!ModelState.IsValid) return Go("Profile", "Check your name and email.");
        var member = (await users.GetUserAsync(User))!;
        member.DisplayName = displayName;
        member.Bio = bio ?? "";
        member.Email = email;
        var result = await users.UpdateAsync(member);
        if (!result.Succeeded) return Error(result, "Profile");
        await auth.RefreshSignInAsync(member);
        return Go("Profile", "Profile updated.");
    }

    [HttpPost]
    public async Task<IActionResult> Password(string current, string replacement)
    {
        if (!ModelState.IsValid) return Go("Profile", "Enter both passwords.");
        var member = (await users.GetUserAsync(User))!;
        var result = await users.ChangePasswordAsync(member, current, replacement);
        if (!result.Succeeded) return Error(result, "Profile");
        await auth.RefreshSignInAsync(member);
        return Go("Profile", "Password updated.");
    }

    [HttpPost]
    public async Task<IActionResult> Create(string title, string description)
    {
        if (!ModelState.IsValid) return Go("Index", "Enter a title and text.");
        db.Entries.Add(new Entry { Title = title, Description = description, AuthorId = Me });
        await db.SaveChangesAsync();
        return Go();
    }

    public async Task<IActionResult> Index() =>
        View(await db.Entries.Where(x => x.AuthorId == Me).OrderByDescending(x => x.Published).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Edit(int id, string title, string description)
    {
        var note = await db.Entries.SingleOrDefaultAsync(x => x.Id == id && x.AuthorId == Me);
        if (note == null) return NotFound();
        if (!ModelState.IsValid) return Go("Index", "Enter a title and text.");
        note.Title = title;
        note.Description = description;
        await db.SaveChangesAsync();
        return Go();
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var count = await db.Entries.Where(x => x.Id == id && x.AuthorId == Me).ExecuteDeleteAsync();
        return count == 0 ? NotFound() : Go();
    }
}
