using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class AppointmentService(AppDbContext db, SchedulingService sched, AccessScope scope, ICurrentUser me)
{
    public static AppointmentDto ToDto(Appointment a) => new(a.Id, a.Pet?.Name ?? "", a.Service?.Name ?? "",
        a.Veterinarian?.FullName ?? "", a.Start, a.End, a.DurationMinutes, a.Price, a.Status.ToString(), a.ExaminationNote);

    static IQueryable<Appointment> WithIncludes(IQueryable<Appointment> q) =>
        q.Include(a => a.Pet).ThenInclude(p => p!.Owner).Include(a => a.Service).Include(a => a.Veterinarian);

    static DateTime Trunc(DateTime d) => new(d.Year, d.Month, d.Day, d.Hour, d.Minute, 0);
    bool CanReview => me.IsAdmin || me.IsVet;

    public async Task<List<Appointment>> ListAsync() =>
        await WithIncludes(await scope.AppointmentsAsync()).AsNoTracking().OrderByDescending(a => a.Start).ToListAsync();

    public async Task<Appointment?> GetAsync(int id) =>
        await WithIncludes(await scope.AppointmentsAsync()).AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);

    public async Task<Result<Appointment>> CreateAsync(CreateAppointmentRequest r)
    {
        if (me.IsVet && !me.IsAdmin) return Result<Appointment>.Fail(Err.Forbidden, "Veterinerler randevu oluşturamaz.");
        var pet = await scope.PetsWritable().FirstOrDefaultAsync(p => p.Id == r.PetId);
        if (pet == null) return Result<Appointment>.Fail(Err.NotFound, "Evcil hayvan bulunamadı.");
        var svc = await db.Services.FirstOrDefaultAsync(s => s.Id == r.ServiceId);
        if (svc == null) return Result<Appointment>.Fail(Err.NotFound, "Hizmet bulunamadı.");

        var start = Trunc(r.Start);
        var error = await sched.ValidateAsync(r.VeterinarianId, svc.Id, start);
        if (error != null) return Result<Appointment>.Fail(Err.Conflict, error);

        var a = new Appointment
        {
            PetId = pet.Id, ServiceId = svc.Id, VeterinarianId = r.VeterinarianId,
            Start = start, End = start.AddMinutes(svc.DurationMinutes),
            DurationMinutes = svc.DurationMinutes, Price = svc.Price,
            Status = AppointmentStatus.Bekliyor, CreatedAt = DateTime.Now
        };
        db.Appointments.Add(a);
        await db.SaveChangesAsync();
        return Result<Appointment>.Success(a);
    }

    public async Task<Result<Appointment>> UpdateAsync(int id, CreateAppointmentRequest r)
    {
        var a = await scope.AppointmentsWritable().FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return Result<Appointment>.Fail(Err.NotFound, "Randevu bulunamadı.");
        if (a.Status == AppointmentStatus.Tamamlandi || (!me.IsAdmin && a.Status != AppointmentStatus.Bekliyor))
            return Result<Appointment>.Fail(Err.Invalid, "Yalnızca bekleyen randevular düzenlenebilir.");
        if (!await scope.PetsWritable().AnyAsync(p => p.Id == r.PetId))
            return Result<Appointment>.Fail(Err.NotFound, "Evcil hayvan bulunamadı.");
        var svc = await db.Services.FirstOrDefaultAsync(s => s.Id == r.ServiceId);
        if (svc == null) return Result<Appointment>.Fail(Err.NotFound, "Hizmet bulunamadı.");

        var start = Trunc(r.Start);
        var error = await sched.ValidateAsync(r.VeterinarianId, svc.Id, start, id);
        if (error != null) return Result<Appointment>.Fail(Err.Conflict, error);

        a.PetId = r.PetId; a.ServiceId = svc.Id; a.VeterinarianId = r.VeterinarianId;
        a.Start = start; a.End = start.AddMinutes(svc.DurationMinutes);
        a.DurationMinutes = svc.DurationMinutes; a.Price = svc.Price;
        a.Status = AppointmentStatus.Bekliyor;   // değişiklik sonrası yeniden onay gerekir
        await db.SaveChangesAsync();
        return Result<Appointment>.Success(a);
    }

    public async Task<Result<Appointment>> DeleteAsync(int id)
    {
        var a = await scope.AppointmentsWritable().FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return Result<Appointment>.Fail(Err.NotFound, "Randevu bulunamadı.");
        if (!me.IsAdmin && a.Status == AppointmentStatus.Tamamlandi)
            return Result<Appointment>.Fail(Err.Invalid, "Tamamlanan randevu silinemez.");
        db.Appointments.Remove(a);
        await db.SaveChangesAsync();
        return Result<Appointment>.Success(a);
    }

    /// <summary>Admin veya ilgili veteriner onaylar/reddeder.</summary>
    public async Task<Result<Appointment>> SetStatusAsync(int id, bool approve)
    {
        if (!CanReview) return Result<Appointment>.Fail(Err.Forbidden, "Bu işlem için yetkiniz yok.");
        var a = await (await scope.AppointmentsAsync()).FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return Result<Appointment>.Fail(Err.NotFound, "Randevu bulunamadı.");
        if (a.Status != AppointmentStatus.Bekliyor)
            return Result<Appointment>.Fail(Err.Invalid, "Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir/reddedilebilir.");
        a.Status = approve ? AppointmentStatus.Onaylandi : AppointmentStatus.Reddedildi;
        await db.SaveChangesAsync();
        return Result<Appointment>.Success(a);
    }

    /// <summary>Onaylı randevu için muayene notu girer ve randevuyu tamamlandı yapar.</summary>
    public async Task<Result<Appointment>> AddNoteAsync(int id, string note)
    {
        if (!CanReview) return Result<Appointment>.Fail(Err.Forbidden, "Bu işlem için yetkiniz yok.");
        note = (note ?? "").Trim();
        if (note.Length == 0 || note.Length > 2000) return Result<Appointment>.Fail(Err.Invalid, "Not 1 - 2000 karakter olmalıdır.");
        var a = await (await scope.AppointmentsAsync()).FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return Result<Appointment>.Fail(Err.NotFound, "Randevu bulunamadı.");
        if (a.Status is not (AppointmentStatus.Onaylandi or AppointmentStatus.Tamamlandi))
            return Result<Appointment>.Fail(Err.Invalid, "Muayene notu yalnızca onaylanmış randevulara girilebilir.");
        a.ExaminationNote = note;
        a.Status = AppointmentStatus.Tamamlandi;
        await db.SaveChangesAsync();
        return Result<Appointment>.Success(a);
    }
}
