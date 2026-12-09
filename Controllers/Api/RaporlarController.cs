using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Security;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
public class RaporlarController(ReportService reports) : ControllerBase
{
    /// <summary>GET /api/raporlar/hizmet?from=2026-01-01&amp;to=2026-12-31 — hizmete göre randevu sayısı ve ciro.</summary>
    [HttpGet("api/raporlar/hizmet"), Authorize(Roles = Roles.Admin, AuthenticationSchemes = Auth.Both)]
    public async Task<ActionResult<List<ServiceReportDto>>> Hizmet([FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        if (from != null && to != null && from > to) return BadRequest(new { message = "from, to'dan büyük olamaz." });
        return Ok(await reports.ByServiceAsync(from, to));
    }
}
