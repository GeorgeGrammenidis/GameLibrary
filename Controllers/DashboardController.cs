using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GameLibrary.Data;
using GameLibrary.Models;

public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Dashboard(string searchTerm)
    {
        if (HttpContext.Session.GetInt32("UserId") == null)
            return RedirectToAction("Index", "Home");

        List<dynamic> results = new List<dynamic>();


        if (!string.IsNullOrEmpty(searchTerm))
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            results = await _context.Games
                .Where(g => g.name.ToLower().Contains(searchTerm.ToLower()))
                .Select(g => new
                {
                    Game = g,
                    UserScore = _context.Rates
                        .Where(r => r.user_id == userId && r.game_id == g.id)
                        .Select(r => (int?)r.score)
                        .FirstOrDefault()
                })
                .ToListAsync<dynamic>();
        }

        ViewBag.SearchTerm = searchTerm;
        return View(results);
    }

    [HttpPost]
    public async Task<IActionResult> AddToBucketList(int gameId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        if (userId == null)
            return RedirectToAction("Index", "Home"); // Not logged in

        // Check if already exists
        bool exists = await _context.bucket_list
            .AnyAsync(b => b.user_id == userId && b.game_id == gameId);

        if (!exists)
        {
            var entry = new Bucket_List
            {
                user_id = userId.Value,
                game_id = gameId
            };
            _context.bucket_list.Add(entry);
            await _context.SaveChangesAsync();
        }

        // Redirect back to the Dashboard search page (you can preserve the search term)
        return Redirect(Request.Headers["Referer"].ToString());
    }

    [HttpPost]
    public async Task<IActionResult> RateGame(int gameId, int? score)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Index", "Home");

        // No score = no entry
        if (score == null)
            return Redirect(Request.Headers["Referer"].ToString());

        // Check if rating already exists
        var existing = await _context.Rates
            .FirstOrDefaultAsync(r => r.user_id == userId && r.game_id == gameId);

        if (existing == null)
        {
            var rating = new Rate
            {
                user_id = userId.Value,
                game_id = gameId,
                score = score.Value,
                review = null
            };

            _context.Rates.Add(rating);
        }
        else
        {
            // Update score if already rated
            existing.score = score.Value;
            _context.Rates.Update(existing);
        }

        await _context.SaveChangesAsync();

        return Redirect(Request.Headers["Referer"].ToString());
    }

    [HttpPost]
    public async Task<IActionResult> AddToFavorites(int gameId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        if (userId == null)
            return RedirectToAction("Index", "Home");

        // Count current favorites
        int favoriteCount = await _context.Favorites
            .CountAsync(f => f.user_id == userId);

        // Enforce max 5 favorites per user
        if (favoriteCount >= 5)
            return Redirect(Request.Headers["Referer"].ToString());

        // Prevent duplicates
        bool exists = await _context.Favorites
            .AnyAsync(f => f.user_id == userId && f.game_id == gameId);

        if (!exists)
        {
            var fav = new Favorite
            {
                user_id = userId.Value,
                game_id = gameId
            };

            _context.Favorites.Add(fav);
            await _context.SaveChangesAsync();
        }

        return Redirect(Request.Headers["Referer"].ToString());


    }

    public async Task<IActionResult> Game(int id)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        var game = await _context.Games
            .FirstOrDefaultAsync(g => g.id == id);

        if (game == null)
            return NotFound();

        var userRating = await _context.Rates
        .FirstOrDefaultAsync(r => r.user_id == userId && r.game_id == id);

        var allRatings = await _context.Rates
            .Where(r => r.game_id == id)
            .Join(
                _context.Users,
                r => r.user_id,
                u => u.id,
                (r, u) => new
                {
                    Rate = r,
                    Username = u.Username
                }
            )
            .ToListAsync();

        double? averageScore = null;
        if (allRatings.Count > 0)
            averageScore = allRatings.Average(r => r.Rate.score);

        var reviews = allRatings
            .Where(r => r.Rate.review != null && r.Rate.review != "")
            .ToList();

        var ratingsOnly = allRatings
            .Where(r => r.Rate.review == null || r.Rate.review == "")
            .ToList();

        ViewBag.UserRating = userRating;
        ViewBag.AverageScore = averageScore;
        ViewBag.Reviews = reviews;
        ViewBag.RatingsOnly = ratingsOnly;


        return View(game);
    }

    [HttpPost]
    public async Task<IActionResult> SubmitReview(int gameId, int score, string review)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Index", "Home");

        var existing = await _context.Rates
            .FirstOrDefaultAsync(r => r.user_id == userId && r.game_id == gameId);

        if (existing == null)
        {
            var entry = new Rate
            {
                user_id = userId.Value,
                game_id = gameId,
                score = score,
                review = review
            };

            _context.Rates.Add(entry);
        }
        else
        {
            existing.score = score;
            existing.review = review;
            _context.Rates.Update(existing);
        }

        await _context.SaveChangesAsync();

        return RedirectToAction("Game", new { id = gameId });
    }

    public async Task<IActionResult> TopGames()
    {
        // Total users count
        int totalUsers = await _context.Users.CountAsync();

        // Dynamic minimum vote threshold
        double m = totalUsers < 10000 ? totalUsers * 0.01 : 100;

        // Global average rating (C)
        double globalAverage = await _context.Rates.AverageAsync(r => r.score);

        // Compute Bayesian weighted scores
        var topGames = await _context.Rates
            .GroupBy(r => r.game_id)
            .Select(group => new
            {
                GameId = group.Key,
                VoteCount = group.Count(),
                AvgRating = group.Average(r => r.score)
            })
            .Join(_context.Games,
                g => g.GameId,
                game => game.id,
                (g, game) => new
                {
                    Game = game,
                    VoteCount = g.VoteCount,
                    AvgRating = g.AvgRating,
                    WeightedScore =
                        ((double)g.VoteCount / (g.VoteCount + m)) * g.AvgRating +
                        (m / (g.VoteCount + m)) * globalAverage
                })
            .OrderByDescending(x => x.WeightedScore)
            .ThenByDescending(x => x.VoteCount)
            .Take(50)
            .ToListAsync();

        ViewBag.MinVotes = m;
        ViewBag.GlobalAverage = globalAverage;

        return View(topGames);
    }

}
