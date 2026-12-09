using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Security;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/randevular")]
public class RandevularController(AppointmentService svc) : ControllerBase
{
    [HttpGet, Authorize(AuthenticationSchemes = Auth.Both)]
    public async Task<ActionResult<List<AppointmentDto>>> List() =>
        Ok((await svc.ListAsync()).Select(AppointmentService.ToDto).ToList());

    [HttpGet("{id:int}"), Authorize(AuthenticationSchemes = Auth.Both)]
    public async Task<IActionResult> Get(int id)
    {
        var a = await svc.GetAsync(id);
        return a == null ? NotFound(new { message = "Randevu bulunamadı." }) : Ok(AppointmentService.ToDto(a));
    }

    /// <summary>POST /api/randevular — yalnızca Bearer token ile (cookie kabul edilmez: CSRF riski yok). 201 / 400 / 404 / 409.</summary>
    [HttpPost, IgnoreAntiforgeryToken, Authorize(AuthenticationSchemes = ApiTokenHandler.Scheme)]
    public async Task<IActionResult> Create([FromBody] CreateAppointmentRequest req)
    {
        if (req.PetId <= 0 || req.ServiceId <= 0 || req.VeterinarianId <= 0) return BadRequest(new { message = "PetId, ServiceId ve VeterinarianId zorunludur." });
        var r = await svc.CreateAsync(req);
        if (!r.Ok) return this.Fail(r);
        var full = await svc.GetAsync(r.Data!.Id);
        return CreatedAtAction(nameof(Get), new { id = r.Data.Id }, AppointmentService.ToDto(full!));
    }
}
