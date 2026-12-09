using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Security;

namespace VetKlinik.Controllers;

public class AccountController(UserManager<AppUser> users, SignInManager<AppUser> signIn) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginVm());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginVm vm, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(vm);
        var r = await signIn.PasswordSignInAsync(vm.Email, vm.Password, vm.RememberMe, lockoutOnFailure: true);
        if (r.Succeeded)
            return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home");
        ModelState.AddModelError("", r.IsLockedOut ? "Hesap geçici olarak kilitlendi, daha sonra deneyin." : "E-posta veya şifre hatalı.");
        return View(vm);
    }

    [HttpGet] public IActionResult Register() => View(new RegisterVm());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var user = new AppUser { UserName = vm.Email, Email = vm.Email, FullName = vm.FullName, EmailConfirmed = true };
        var res = await users.CreateAsync(user, vm.Password);
        if (!res.Succeeded)
        {
            foreach (var e in res.Errors) ModelState.AddModelError("", e.Description);
            return View(vm);
        }
        await users.AddToRoleAsync(user, Roles.Member);   // kayıt olan herkes "Üye"
        await signIn.SignInAsync(user, isPersistent: false);
        TempData["Success"] = "Kaydınız oluşturuldu. Hoş geldiniz!";
        return RedirectToAction("Index", "Pets");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();

    // ---- MCP / API için kişisel token ----
    [Authorize] public IActionResult ApiToken() => View();

    [Authorize, HttpPost]
    public async Task<IActionResult> GenerateToken()
    {
        var user = await users.GetUserAsync(User);
        if (user == null) return Challenge();
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        user.ApiTokenHash = TokenHasher.Hash(token);
        await users.UpdateAsync(user);
        TempData["NewToken"] = token;   // yalnızca bir kez gösterilir
        return RedirectToAction(nameof(ApiToken));
    }
}
