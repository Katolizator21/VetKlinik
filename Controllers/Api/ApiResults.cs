using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

public static class ApiResults
{
    public static IActionResult Fail<T>(this ControllerBase c, Result<T> r) => r.Error switch
    {
        Err.NotFound => c.NotFound(new { message = r.Message }),
        Err.Forbidden => c.StatusCode(StatusCodes.Status403Forbidden, new { message = r.Message }),
        Err.Conflict => c.Conflict(new { message = r.Message }),
        _ => c.BadRequest(new { message = r.Message })
    };
}
