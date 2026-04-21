using GameLibrary.Data;
using GameLibrary.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class RecommendationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public RecommendationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Recommendations()
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        if (userId == null)
            return RedirectToAction("Index", "Home");

        // Current user's ratings
        var myRatings = await _context.Rates
            .Where(r => r.user_id == userId)
            .ToDictionaryAsync(r => r.game_id, r => r.score);

        if (myRatings.Count == 0)
            return View(new List<Game>());

        // Other users ratings
        var otherRatings = await _context.Rates
            .Where(r => r.user_id != userId)
            .ToListAsync();

        var grouped = otherRatings
            .GroupBy(r => r.user_id);

        Dictionary<int, double> similarityScores = new();

        foreach (var group in grouped)
        {
            var otherUserRatings = group.ToDictionary(r => r.game_id, r => r.score);

            var commonGames = myRatings.Keys.Intersect(otherUserRatings.Keys).ToList();

            if (commonGames.Count == 0)
                continue;

            double dot = 0;
            double magA = 0;
            double magB = 0;

            foreach (var gameId in commonGames)
            {
                dot += myRatings[gameId] * otherUserRatings[gameId];
            }

            foreach (var val in myRatings.Values)
                magA += val * val;

            foreach (var val in otherUserRatings.Values)
                magB += val * val;

            double cosine = dot / (Math.Sqrt(magA) * Math.Sqrt(magB));

            // Overlap weighting
            double weighted = cosine * (commonGames.Count / (commonGames.Count + 10.0));

            similarityScores[group.Key] = weighted;
        }

        // Build recommendation scores
        Dictionary<int, double> recommendations = new();

        foreach (var pair in similarityScores)
        {
            int otherUserId = pair.Key;
            double weight = pair.Value;

            var ratings = await _context.Rates
                .Where(r => r.user_id == otherUserId && r.score >= 4)
                .ToListAsync();

            foreach (var r in ratings)
            {
                if (myRatings.ContainsKey(r.game_id))
                    continue;

                if (!recommendations.ContainsKey(r.game_id))
                    recommendations[r.game_id] = 0;

                recommendations[r.game_id] += r.score * weight;
            }
        }

        var gameIds = recommendations
            .OrderByDescending(r => r.Value)
            .Select(r => r.Key)
            .Take(30)
            .ToList();

        var games = await _context.Games
            .Where(g => gameIds.Contains(g.id))
            .ToListAsync();

        return View(games);
    }
}
