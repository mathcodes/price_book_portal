using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PriceBook.Web.Models;

namespace PriceBook.Web.Controllers;

// Summary:
// Controller for handling home page (Index), privacy page (Privacy), and error page (Error) actions.
// ResponseCache attribute is used to control caching behavior for the error page by setting it to not be cached.
// The Error action returns the error view with the current request ID for troubleshooting purposes. ErrorViewModel is a model that contains the RequestId property.
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
