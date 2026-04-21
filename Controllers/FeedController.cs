using GameLibrary.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class FeedController : Controller
{
    private readonly ApplicationDbContext _context;

    public FeedController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Feed()
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        if (userId == null)
            return RedirectToAction("Index", "Home");

        var friendIds = await _context.Friendships
            .Where(f => f.user_id == userId)
            .Select(f => f.friend_id)
            .ToListAsync();

        var feed = await _context.Rates
            .Where(r => friendIds.Contains(r.user_id))
            .Join(_context.Users,
                r => r.user_id,
                u => u.id,
                (r, u) => new { r, u })
            .Join(_context.Games,
                x => x.r.game_id,
                g => g.id,
                (x, g) => new
                {
                    Username = x.u.Username,
                    GameId = g.id,
                    GameName = g.name,
                    Score = x.r.score,
                    Review = x.r.review
                })
            .OrderByDescending(x => x.GameId)
            .Take(20)
            .ToListAsync();

        return View(feed);
    }
}
