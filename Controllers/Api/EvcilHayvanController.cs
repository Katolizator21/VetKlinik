using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Security;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
public class EvcilHayvanController(VaccinationService vacc) : ControllerBase
{
    /// <summary>GET /api/evcilhayvan/{id}/asilar — aşı geçmişi + yaklaşan + gecikmiş aşılar (yalnızca yetkili kullanıcı).</summary>
    [HttpGet("api/evcilhayvan/{id:int}/asilar"), Authorize(AuthenticationSchemes = Auth.Both)]
    public async Task<IActionResult> Asilar(int id)
    {
        var r = await vacc.GetScheduleAsync(id);
        return r.Ok ? Ok(r.Data) : this.Fail(r);
    }
}
