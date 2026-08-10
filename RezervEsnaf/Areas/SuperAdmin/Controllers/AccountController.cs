using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RezervEsnaf.Areas.SuperAdmin.Models;
using RezervEsnaf.Domain.Constants;
using RezervEsnaf.Domain.Entities;

namespace RezervEsnaf.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
public class AccountController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;

    public AccountController(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Login()
    {
        if (User.Identity?.IsAuthenticated == true
            && User.IsInRole(AppRoles.SuperAdmin))
        {
            return RedirectToAction("Index", "Dashboard");
        }

        await _signInManager.SignOutAsync();

        return View(new SuperAdminLoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(SuperAdminLoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var username = model.Username.Trim();
        var user = await _userManager.FindByNameAsync(username);

        if (user is not null)
        {
            var passwordResult = await _signInManager.CheckPasswordSignInAsync(
                user,
                model.Password,
                lockoutOnFailure: true);

            if (passwordResult.Succeeded
                && await _userManager.IsInRoleAsync(user, AppRoles.SuperAdmin))
            {
                await _signInManager.SignInAsync(user, model.RememberMe);

                return RedirectToAction("Index", "Dashboard");
            }

            if (passwordResult.IsLockedOut)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Çok fazla başarısız deneme yapıldı. Lütfen 15 dakika sonra tekrar deneyin.");

                return View(model);
            }
        }

        ModelState.AddModelError(string.Empty, "Kullanıcı adı veya parola hatalı.");

        return View(model);
    }
}
