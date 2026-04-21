using GameLibrary.Data;
using GameLibrary.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class CommunityController : Controller
{
    private readonly ApplicationDbContext _context;

    public CommunityController(ApplicationDbContext context)
    {
        _context = context;
    }

    // COMMUNITY PAGE (User Search + Requests + Friends)
    public async Task<IActionResult> Community(string searchTerm)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        List<User> users = new List<User>();

        if (!string.IsNullOrEmpty(searchTerm))
        {
            users = await _context.Users
                .Where(u => u.Username.ToLower().Contains(searchTerm.ToLower())
                         && u.id != userId) // ✅ avoid showing self
                .ToListAsync();
        }

        var pendingRequests = new List<object>();
        var friends = new List<User>();

        if (userId != null)
        {
            pendingRequests = await _context.Requests
                .Where(r => r.receiver_id == userId)
                .Join(_context.Users,
                    r => r.sender_id,
                    u => u.id,
                    (r, u) => new { u.id, u.Username })
                .ToListAsync<object>();

            friends = await _context.Friendships
                .Where(f => f.user_id == userId)
                .Join(_context.Users,
                    f => f.friend_id,
                    u => u.id,
                    (f, u) => u)
                .ToListAsync();
        }

        ViewBag.SearchTerm = searchTerm;
        ViewBag.PendingRequests = pendingRequests;
        ViewBag.Friends = friends;

        return View(users);
    }

    // USER PROFILE PAGE
    public async Task<IActionResult> Profile(int userId)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.id == userId);

        if (user == null)
            return NotFound();

        var favorites = await _context.Favorites
            .Where(f => f.user_id == userId)
            .Join(_context.Games,
                f => f.game_id,
                g => g.id,
                (f, g) => g)
            .ToListAsync();

        var bucketList = await _context.bucket_list
            .Where(b => b.user_id == userId)
            .Join(_context.Games,
                b => b.game_id,
                g => g.id,
                (b, g) => g)
            .ToListAsync();

        var library = await _context.Rates
            .Where(r => r.user_id == userId)
            .Join(_context.Games,
                r => r.game_id,
                g => g.id,
                (r, g) => new
                {
                    Game = g,
                    Score = r.score,
                    Review = r.review
                })
            .ToListAsync();

        var reviews = await _context.Rates
            .Where(r => r.user_id == userId && r.review != null)
            .Join(_context.Games,
                r => r.game_id,
                g => g.id,
                (r, g) => new
                {
                    GameId = g.id,
                    GameName = g.name,
                    Score = r.score,
                    Review = r.review
                })
            .ToListAsync();

        ViewBag.User = user;
        ViewBag.Favorites = favorites;
        ViewBag.BucketList = bucketList;
        ViewBag.Library = library;
        ViewBag.Reviews = reviews;

        return View();
    }

    // SEND FRIEND REQUEST
    [HttpPost]
    public async Task<IActionResult> SendRequest(int receiverId)
    {
        var senderId = HttpContext.Session.GetInt32("UserId");

        if (senderId == null)
            return RedirectToAction("Index", "Home");

        if (senderId == receiverId)
            return Redirect(Request.Headers["Referer"].ToString());

        bool exists = await _context.Requests.AnyAsync(r =>
            r.sender_id == senderId && r.receiver_id == receiverId);

        bool alreadyFriends = await _context.Friendships.AnyAsync(f =>
            f.user_id == senderId && f.friend_id == receiverId);

        if (!exists && !alreadyFriends)
        {
            _context.Requests.Add(new Request
            {
                sender_id = senderId.Value,
                receiver_id = receiverId
            });

            await _context.SaveChangesAsync();
        }

        return Redirect(Request.Headers["Referer"].ToString());
    }

    // ACCEPT FRIEND REQUEST
    [HttpPost]
    public async Task<IActionResult> AcceptRequest(int senderId)
    {
        var receiverId = HttpContext.Session.GetInt32("UserId");

        if (receiverId == null)
            return RedirectToAction("Index", "Home");

        var request = await _context.Requests
            .FirstOrDefaultAsync(r => r.sender_id == senderId && r.receiver_id == receiverId);

        if (request != null)
        {
            _context.Requests.Remove(request);

            var reverse = await _context.Requests
                .FirstOrDefaultAsync(r => r.sender_id == receiverId && r.receiver_id == senderId);

            if (reverse != null)
                _context.Requests.Remove(reverse);

            _context.Friendships.Add(new Friendship
            {
                user_id = senderId,
                friend_id = receiverId.Value
            });

            _context.Friendships.Add(new Friendship
            {
                user_id = receiverId.Value,
                friend_id = senderId
            });

            await _context.SaveChangesAsync();
        }

        return RedirectToAction("Community");
    }

    // DECLINE FRIEND REQUEST
    [HttpPost]
    public async Task<IActionResult> DeclineRequest(int senderId)
    {
        var receiverId = HttpContext.Session.GetInt32("UserId");

        if (receiverId == null)
            return RedirectToAction("Index", "Home");

        var request = await _context.Requests
            .FirstOrDefaultAsync(r => r.sender_id == senderId && r.receiver_id == receiverId);

        if (request != null)
        {
            _context.Requests.Remove(request);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction("Community");
    }

    // ✅ REMOVE FRIEND (NEW — minimal addition)
    [HttpPost]
    public async Task<IActionResult> RemoveFriend(int friendId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Index", "Home");

        var entry1 = await _context.Friendships
            .FirstOrDefaultAsync(f => f.user_id == userId && f.friend_id == friendId);

        var entry2 = await _context.Friendships
            .FirstOrDefaultAsync(f => f.user_id == friendId && f.friend_id == userId);

        if (entry1 != null) _context.Friendships.Remove(entry1);
        if (entry2 != null) _context.Friendships.Remove(entry2);

        await _context.SaveChangesAsync();

        return RedirectToAction("Community");
    }
}
