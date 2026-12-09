using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Helpers;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize]
public class AppointmentsController(AppointmentService svc, SchedulingService sched, AccessScope scope) : Controller
{
    public async Task<IActionResult> Index() => View(await svc.ListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var a = await svc.GetAsync(id);
        return a == null ? NotFound() : View(a);
    }

    [Authorize(Roles = Roles.AdminOrMember)]
    public async Task<IActionResult> Create(int? petId) => View("Form", await Prep(new AppointmentFormVm { PetId = petId ?? 0 }));

    [HttpPost, Authorize(Roles = Roles.AdminOrMember)]
    public async Task<IActionResult> Create(AppointmentFormVm vm)
    {
        if (ModelState.IsValid && TryStart(vm, out var start))
        {
            var r = await svc.CreateAsync(new(vm.PetId, vm.ServiceId, vm.VeterinarianId, start));
            if (r.Ok)
            {
                TempData["Success"] = "Randevu talebiniz alındı; hekim/admin onayı bekleniyor.";
                return RedirectToAction(nameof(Details), new { id = r.Data!.Id });
            }
            ModelState.AddModelError("", r.Message!);
        }
        return View("Form", await Prep(vm));
    }

    [Authorize(Roles = Roles.AdminOrMember)]
    public async Task<IActionResult> Edit(int id)
    {
        var a = await svc.GetAsync(id);
        if (a == null) return NotFound();
        return View("Form", await Prep(new AppointmentFormVm
        {
            Id = a.Id, PetId = a.PetId, ServiceId = a.ServiceId, VeterinarianId = a.VeterinarianId,
            Date = DateOnly.FromDateTime(a.Start), Time = a.Start.ToString("HH:mm", CultureInfo.InvariantCulture)
        }));
    }

    [HttpPost, Authorize(Roles = Roles.AdminOrMember)]
    public async Task<IActionResult> Edit(int id, AppointmentFormVm vm)
    {
        vm.Id = id;
        if (ModelState.IsValid && TryStart(vm, out var start))
        {
            var r = await svc.UpdateAsync(id, new(vm.PetId, vm.ServiceId, vm.VeterinarianId, start));
            if (r.Ok)
            {
                TempData["Success"] = "Randevu güncellendi; yeniden onaya gönderildi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            if (r.Error == Err.NotFound) return NotFound();
            ModelState.AddModelError("", r.Message!);
        }
        return View("Form", await Prep(vm));
    }

    [HttpPost, Authorize(Roles = Roles.AdminOrMember)]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await svc.DeleteAsync(id);
        if (r.Error == Err.NotFound) return NotFound();
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? "Randevu silindi." : r.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = Roles.Admin + "," + Roles.Vet)]
    public Task<IActionResult> Approve(int id) => Review(id, true);

    [HttpPost, Authorize(Roles = Roles.Admin + "," + Roles.Vet)]
    public Task<IActionResult> Reject(int id) => Review(id, false);

    async Task<IActionResult> Review(int id, bool approve)
    {
        var r = await svc.SetStatusAsync(id, approve);
        if (r.Error == Err.NotFound) return NotFound();
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? (approve ? "Randevu onaylandı." : "Randevu reddedildi.") : r.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, Authorize(Roles = Roles.Admin + "," + Roles.Vet)]
    public async Task<IActionResult> Note(int id, string note)
    {
        var r = await svc.AddNoteAsync(id, note);
        if (r.Error == Err.NotFound) return NotFound();
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? "Muayene notu kaydedildi; randevu tamamlandı." : r.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---- yardımcılar ----
    static bool TryStart(AppointmentFormVm vm, out DateTime start)
    {
        start = default;
        if (vm.Date == null || !TimeOnly.TryParseExact(vm.Time ?? "", "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)) return false;
        start = vm.Date.Value.ToDateTime(t);
        return true;
    }

    async Task<AppointmentFormVm> Prep(AppointmentFormVm vm)
    {
        vm.Pets = await scope.PetsWritable().OrderBy(p => p.Name).Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToListAsync();
        vm.Services = (await sched.GetServicesAsync())
            .Select(s => new SelectListItem($"{s.Name} - {s.Clinic} ({s.DurationMinutes} dk, {s.Price.TL()})", s.Id.ToString())).ToList();
        return vm;
    }
}
