using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using JwtAuthToken.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace JwtAuthToken.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {


        return View();
    }


    [Authorize]
    public IActionResult Dashboard()
    {
        var username = User.FindFirstValue(ClaimTypes.Name);
        var email = User.FindFirstValue(ClaimTypes.Email);

        ViewBag.Username = username;
        ViewBag.Email = email;

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
