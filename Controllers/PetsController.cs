using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize]
public class PetsController(AppDbContext db, AccessScope scope, ICurrentUser me, IWebHostEnvironment env, UserManager<AppUser> users) : Controller
{
    static readonly string[] AllowedExt = [".jpg", ".jpeg", ".png", ".webp"];

    public async Task<IActionResult> Index() =>
        View(await (await scope.PetsAsync()).AsNoTracking().Include(p => p.Owner).OrderBy(p => p.Name).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var pet = await (await scope.PetsAsync()).AsNoTracking()
            .Include(p => p.Owner).Include(p => p.Vaccinations)
            .Include(p => p.Appointments).ThenInclude(a => a.Service)
            .Include(p => p.Appointments).ThenInclude(a => a.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (pet == null) return NotFound();     // başkasının hayvanı: varlığı bile sızdırılmaz
        ViewBag.CanWrite = await scope.PetsWritable().AnyAsync(p => p.Id == id);
        return View(pet);
    }

    [Authorize(Roles = Roles.AdminOrMember)]
    public async Task<IActionResult> Create() => View("Form", await Prep(new PetFormVm()));

    [HttpPost, Authorize(Roles = Roles.AdminOrMember)]
    public async Task<IActionResult> Create(PetFormVm vm)
    {
        var ownerId = me.IsAdmin ? vm.OwnerId : me.UserId;
        if (string.IsNullOrEmpty(ownerId)) ModelState.AddModelError(nameof(vm.OwnerId), "Sahip seçiniz");
        Validate(vm);
        if (!ModelState.IsValid) return View("Form", await Prep(vm));

        var photo = await SavePhoto(vm.Photo);
        db.Pets.Add(new Pet
        {
            OwnerId = ownerId!, Name = vm.Name.Trim(), Species = vm.Species.Trim(), Breed = vm.Breed?.Trim(),
            BirthDate = vm.BirthDate!.Value, Weight = vm.Weight, PhotoPath = photo
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "Evcil hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.AdminOrMember)]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await scope.PetsWritable().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound();
        return View("Form", await Prep(new PetFormVm
        {
            Id = p.Id, Name = p.Name, Species = p.Species, Breed = p.Breed, BirthDate = p.BirthDate,
            Weight = p.Weight, PhotoPath = p.PhotoPath, OwnerId = p.OwnerId
        }));
    }

    [HttpPost, Authorize(Roles = Roles.AdminOrMember)]
    public async Task<IActionResult> Edit(int id, PetFormVm vm)
    {
        var p = await scope.PetsWritable().FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound();
        Validate(vm);
        if (!ModelState.IsValid) { vm.Id = id; vm.PhotoPath = p.PhotoPath; return View("Form", await Prep(vm)); }

        p.Name = vm.Name.Trim(); p.Species = vm.Species.Trim(); p.Breed = vm.Breed?.Trim();
        p.BirthDate = vm.BirthDate!.Value; p.Weight = vm.Weight;
        if (me.IsAdmin && !string.IsNullOrEmpty(vm.OwnerId)) p.OwnerId = vm.OwnerId;
        var photo = await SavePhoto(vm.Photo);
        if (photo != null) { DeletePhoto(p.PhotoPath); p.PhotoPath = photo; }
        await db.SaveChangesAsync();
        TempData["Success"] = "Evcil hayvan güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, Authorize(Roles = Roles.AdminOrMember)]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await scope.PetsWritable().FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound();
        DeletePhoto(p.PhotoPath);
        db.Pets.Remove(p);   // aşı kayıtları ve randevular cascade ile silinir
        await db.SaveChangesAsync();
        TempData["Success"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---- yardımcılar ----
    async Task<PetFormVm> Prep(PetFormVm vm)
    {
        if (me.IsAdmin)
            vm.Owners = (await users.GetUsersInRoleAsync(Roles.Member))
                .Select(u => new SelectListItem($"{u.FullName} ({u.Email})", u.Id)).ToList();
        return vm;
    }

    void Validate(PetFormVm vm)
    {
        if (vm.BirthDate > DateOnly.FromDateTime(DateTime.Today)) ModelState.AddModelError(nameof(vm.BirthDate), "Doğum tarihi gelecekte olamaz");
        if (vm.Photo is { Length: > 0 } f)
        {
            if (!AllowedExt.Contains(Path.GetExtension(f.FileName).ToLowerInvariant()))
                ModelState.AddModelError(nameof(vm.Photo), "Yalnızca jpg, png veya webp yüklenebilir");
            else if (f.Length > 2 * 1024 * 1024)
                ModelState.AddModelError(nameof(vm.Photo), "Fotoğraf en fazla 2 MB olabilir");
        }
    }

    async Task<string?> SavePhoto(IFormFile? f)
    {
        if (f == null || f.Length == 0) return null;
        var dir = Path.Combine(env.WebRootPath, "uploads");
        Directory.CreateDirectory(dir);
        var name = Guid.NewGuid().ToString("N") + Path.GetExtension(f.FileName).ToLowerInvariant();
        await using var fs = System.IO.File.Create(Path.Combine(dir, name));
        await f.CopyToAsync(fs);
        return "/uploads/" + name;
    }

    void DeletePhoto(string? path)
    {
        if (string.IsNullOrEmpty(path)) return;
        var full = Path.Combine(env.WebRootPath, "uploads", Path.GetFileName(path));
        if (System.IO.File.Exists(full)) System.IO.File.Delete(full);
    }
}
