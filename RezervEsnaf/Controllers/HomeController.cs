using Microsoft.AspNetCore.Mvc;

namespace RezervEsnaf.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
