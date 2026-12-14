using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public enum Err { None, NotFound, Forbidden, Invalid, Conflict }

public record Result<T>(bool Ok, T? Data, Err Error, string? Message)
{
    public static Result<T> Success(T data) => new(true, data, Err.None, null);
    public static Result<T> Fail(Err e, string msg) => new(false, default, e, msg);
}

public interface ICurrentUser
{
    string? UserId { get; }
    bool IsAdmin { get; }
    bool IsVet { get; }
}

public class CurrentUser(IHttpContextAccessor ctx) : ICurrentUser
{
    ClaimsPrincipal? P => ctx.HttpContext?.User;
    public string? UserId => P?.FindFirstValue(ClaimTypes.NameIdentifier);
    public bool IsAdmin => P?.IsInRole(Roles.Admin) ?? false;
    public bool IsVet => P?.IsInRole(Roles.Vet) ?? false;
}

/// <summary>
/// Yetkilendirmenin TEK noktası: MVC, REST API ve MCP aynı sorgu kapsamlarını kullanır.
/// Üye yalnızca kendi hayvan/randevusunu, veteriner yalnızca kendi randevularını (ve o randevulardaki hayvanları),
/// admin her şeyi görür. Kapsam dışındaki kayıt "bulunamadı" gibi davranır (IDOR koruması).
/// </summary>
public class AccessScope(AppDbContext db, ICurrentUser me)
{
    int? _vetId; bool _loaded;

    async Task<int?> VetIdAsync()
    {
        if (!_loaded)
        {
            var uid = me.UserId;
            _vetId = await db.Veterinarians.Where(v => v.UserId == uid).Select(v => (int?)v.Id).FirstOrDefaultAsync();
            _loaded = true;
        }
        return _vetId;
    }

    public async Task<IQueryable<Pet>> PetsAsync()
    {
        if (me.IsAdmin) return db.Pets;
        if (me.IsVet)
        {
            var vid = await VetIdAsync();
            return db.Pets.Where(p => p.Appointments.Any(a => a.VeterinarianId == vid));
        }
        var uid = me.UserId;
        return db.Pets.Where(p => p.OwnerId == uid);
    }

    /// <summary>Düzenleyebilen/silebilen kapsam: admin hepsi, üye kendi hayvanları, veteriner hiçbiri.</summary>
    public IQueryable<Pet> PetsWritable()
    {
        if (me.IsAdmin) return db.Pets;
        if (me.IsVet) return db.Pets.Where(_ => false);
        var uid = me.UserId;
        return db.Pets.Where(p => p.OwnerId == uid);
    }

    public async Task<IQueryable<Appointment>> AppointmentsAsync()
    {
        if (me.IsAdmin) return db.Appointments;
        if (me.IsVet)
        {
            var vid = await VetIdAsync();
            return db.Appointments.Where(a => a.VeterinarianId == vid);
        }
        var uid = me.UserId;
        return db.Appointments.Where(a => a.Pet!.OwnerId == uid);
    }

    public IQueryable<Appointment> AppointmentsWritable()
    {
        if (me.IsAdmin) return db.Appointments;
        if (me.IsVet) return db.Appointments.Where(_ => false);
        var uid = me.UserId;
        return db.Appointments.Where(a => a.Pet!.OwnerId == uid);
    }

    public static async Task<(Pet? Pet, string? Error)> FindByNameAsync(IQueryable<Pet> q, string name)
    {
        var n = name.Trim();
        var list = (await q.AsNoTracking().ToListAsync())
            .Where(p => string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase)).ToList();
        return list.Count switch
        {
            0 => (null, $"'{name}' adlı evcil hayvan bulunamadı."),
            1 => (list[0], null),
            _ => (null, $"'{name}' adıyla birden fazla hayvan var; lütfen netleştirin.")
        };
    }
}
