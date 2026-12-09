using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

/// <summary>Aşı kayıtları: hayvana erişimi olan (sahibi, ilgili veteriner, admin) kişi yönetebilir.</summary>
[Authorize]
public class VaccinationsController(AppDbContext db, AccessScope scope) : Controller
{
    async Task<Pet?> FindPet(int petId) => await (await scope.PetsAsync()).AsNoTracking().FirstOrDefaultAsync(p => p.Id == petId);

    async Task<VaccinationRecord?> Load(int id)
    {
        var r = await db.Vaccinations.FirstOrDefaultAsync(v => v.Id == id);
        if (r == null || await FindPet(r.PetId) == null) return null;
        return r;
    }

    void Check(VaccinationRecord r)
    {
        if (r.NextDoseDate != null && r.NextDoseDate <= r.DateGiven)
            ModelState.AddModelError(nameof(r.NextDoseDate), "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır");
    }

    public async Task<IActionResult> Create(int petId)
    {
        var pet = await FindPet(petId);
        if (pet == null) return NotFound();
        ViewBag.PetName = pet.Name;
        return View("Form", new VaccinationRecord { PetId = petId, DateGiven = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost]
    public async Task<IActionResult> Create([Bind("PetId,VaccineName,DateGiven,NextDoseDate")] VaccinationRecord r)
    {
        var pet = await FindPet(r.PetId);
        if (pet == null) return NotFound();
        Check(r);
        if (!ModelState.IsValid) { ViewBag.PetName = pet.Name; return View("Form", r); }
        db.Vaccinations.Add(r);
        await db.SaveChangesAsync();
        TempData["Success"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "Pets", new { id = r.PetId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var r = await Load(id);
        if (r == null) return NotFound();
        ViewBag.PetName = (await FindPet(r.PetId))!.Name;
        return View("Form", r);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind("Id,VaccineName,DateGiven,NextDoseDate")] VaccinationRecord input)
    {
        var r = await Load(id);
        if (r == null || id != input.Id) return NotFound();
        Check(input);
        if (!ModelState.IsValid) { input.PetId = r.PetId; ViewBag.PetName = (await FindPet(r.PetId))!.Name; return View("Form", input); }
        r.VaccineName = input.VaccineName; r.DateGiven = input.DateGiven; r.NextDoseDate = input.NextDoseDate;
        await db.SaveChangesAsync();
        TempData["Success"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "Pets", new { id = r.PetId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await Load(id);
        if (r == null) return NotFound();
        db.Vaccinations.Remove(r);
        await db.SaveChangesAsync();
        TempData["Success"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "Pets", new { id = r.PetId });
    }
}
