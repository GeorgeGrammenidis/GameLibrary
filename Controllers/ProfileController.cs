using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GameLibrary.Data;

public class ProfileController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProfileController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Profile()
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        if (userId == null)
            return RedirectToAction("Index", "Home");

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.id == userId);

        var favorites = await _context.Favorites
            .Where(f => f.user_id == userId)
            .Join(_context.Games,
                f => f.game_id,
                g => g.id,
                (f, g) => g)
            .ToListAsync();

        ViewBag.User = user;
        ViewBag.Favorites = favorites;

        return View();
    }

    [HttpPost]
    public async Task<IActionResult> RemoveFavorite(int gameId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        var fav = await _context.Favorites
            .FirstOrDefaultAsync(f => f.user_id == userId && f.game_id == gameId);

        if (fav != null)
        {
            _context.Favorites.Remove(fav);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction("Profile");
    }

    [HttpPost]
    public async Task<IActionResult> UpdateUsername(string username)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.id == userId);

        if (user != null && !string.IsNullOrWhiteSpace(username))
        {
            user.Username = username;
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction("Profile");
    }

    [HttpPost]
    public async Task<IActionResult> UpdatePassword(string password)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.id == userId);

        if (user != null && !string.IsNullOrWhiteSpace(password))
        {
            user.Password = password; // no hashing per your rules
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction("Profile");
    }

    [HttpPost]
    public async Task<IActionResult> UpdateCaption(string caption)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.id == userId);

        if (user != null)
        {
            user.Caption = caption;
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction("Profile");
    }
}
