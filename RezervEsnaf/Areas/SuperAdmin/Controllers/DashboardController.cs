using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RezervEsnaf.Domain.Constants;

namespace RezervEsnaf.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = AppRoles.SuperAdmin)]
public class DashboardController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Reports()
    {
        return View();
    }
}
