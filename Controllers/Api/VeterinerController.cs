using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Security;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/veteriner")]
public class VeterinerController(SchedulingService sched) : ControllerBase
{
    /// <summary>GET /api/veteriner — tüm veteriner hekimler (DTO).</summary>
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<List<VetDto>>> List() => Ok(await sched.GetVetsAsync());

    /// <summary>GET /api/veteriner/uygun?serviceId=1&amp;date=2026-12-10 — o tarihte hizmet için uygun hekim ve saatler.</summary>
    [HttpGet("uygun"), Authorize(AuthenticationSchemes = Auth.Both)]
    public async Task<IActionResult> Uygun([FromQuery] int serviceId, [FromQuery] DateOnly date, [FromQuery] int? excludeAppointmentId)
    {
        if (serviceId <= 0 || date == default) return BadRequest(new { message = "serviceId ve date zorunludur." });
        if (!await sched.ServiceExistsAsync(serviceId)) return NotFound(new { message = "Hizmet bulunamadı." });
        return Ok(await sched.GetAvailableAsync(serviceId, date, excludeAppointmentId));
    }
}
