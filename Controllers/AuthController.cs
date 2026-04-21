using Microsoft.AspNetCore.Mvc;
using GameLibrary.Data;
using GameLibrary.Models;
using Microsoft.EntityFrameworkCore;

public class AuthController : Controller
{
    private readonly ApplicationDbContext _context;

    public AuthController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    public async Task<IActionResult> Login(string username, string password)
    {
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            ViewBag.Error = "Username and password are required.";
            return View("~/Views/Home/Index.cshtml");
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Username == username && u.Password == password);

        if (user == null)
        {
            ViewBag.Error = "Invalid username or password.";
            return View("~/Views/Home/Index.cshtml");
        }

        HttpContext.Session.SetInt32("UserId", user.id);
        HttpContext.Session.SetString("Username", user.Username);
        return RedirectToAction("Dashboard", "Dashboard");
    }

    [HttpPost]
    public async Task<IActionResult> Register(string username, string password)
    {
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            ViewBag.Error = "Username and password are required.";
            return View("~/Views/Home/Index.cshtml");
        }

        bool userExists = await _context.Users
            .AnyAsync(u => u.Username == username);

        if (userExists)
        {
            ViewBag.Error = "Username already exists.";
            return View("~/Views/Home/Index.cshtml");
        }

        var newUser = new User
        {
            Username = username,
            Password = password
        };

        _context.Users.Add(newUser);
        await _context.SaveChangesAsync();

        ViewBag.Success = "Account created. You can now log in.";
        return View("~/Views/Home/Index.cshtml");
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

}
