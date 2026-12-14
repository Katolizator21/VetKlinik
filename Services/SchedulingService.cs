using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>Hekim müsaitliği ve randevu çakışma kuralları (iş kuralları yalnızca burada).</summary>
public class SchedulingService(AppDbContext db)
{
    const int Step = 15;
    static readonly AppointmentStatus[] ActiveStatuses = [AppointmentStatus.Bekliyor, AppointmentStatus.Onaylandi];
    static int Minutes(TimeOnly t) => t.Hour * 60 + t.Minute;

    public Task<List<VetDto>> GetVetsAsync() => db.Veterinarians.AsNoTracking().OrderBy(v => v.FullName)
        .Select(v => new VetDto(v.Id, v.FullName, v.Specialties, v.Clinic!.Name, v.Services.Select(s => s.Name).ToList()))
        .ToListAsync();

    public Task<List<ServiceDto>> GetServicesAsync() => db.Services.AsNoTracking().OrderBy(s => s.Name)
        .Select(s => new ServiceDto(s.Id, s.Name, s.Clinic!.Name, s.DurationMinutes, s.Price)).ToListAsync();

    public Task<bool> ServiceExistsAsync(int id) => db.Services.AnyAsync(s => s.Id == id);

    /// <summary>Seçilen tarihte, hizmeti verebilen hekimlerin boş başlangıç saatleri.</summary>
    public async Task<List<SlotVetDto>> GetAvailableAsync(int serviceId, DateOnly date, int? excludeAppointmentId = null)
    {
        var svc = await db.Services.AsNoTracking().Include(s => s.Clinic).FirstOrDefaultAsync(s => s.Id == serviceId);
        if (svc?.Clinic == null) return [];

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var vets = await db.Veterinarians.AsNoTracking().Include(v => v.Availabilities)
            .Where(v => v.Services.Any(s => s.Id == serviceId)).OrderBy(v => v.FullName).ToListAsync();

        var vetIds = vets.Select(v => v.Id).ToList();
        var active = ActiveStatuses;
        var ex = excludeAppointmentId ?? -1;
        var busy = await db.Appointments.AsNoTracking()
            .Where(a => vetIds.Contains(a.VeterinarianId) && active.Contains(a.Status) && a.Id != ex && a.Start < dayEnd && a.End > dayStart)
            .Select(a => new { a.VeterinarianId, a.Start, a.End }).ToListAsync();

        var now = DateTime.Now;
        int open = Minutes(svc.Clinic.OpenTime), close = Minutes(svc.Clinic.CloseTime);
        var result = new List<SlotVetDto>();

        foreach (var v in vets)
        {
            var slots = new List<string>();
            foreach (var w in v.Availabilities.Where(a => a.Day == date.DayOfWeek))
            {
                var from = Math.Max(Minutes(w.Start), open);
                var to = Math.Min(Minutes(w.End), close);
                for (var m = from; m + svc.DurationMinutes <= to; m += Step)
                {
                    var start = dayStart.AddMinutes(m);
                    var end = start.AddMinutes(svc.DurationMinutes);
                    if (start < now) continue;
                    if (busy.Any(b => b.VeterinarianId == v.Id && start < b.End && end > b.Start)) continue;
                    slots.Add(start.ToString("HH:mm", CultureInfo.InvariantCulture));
                }
            }
            if (slots.Count > 0) result.Add(new SlotVetDto(v.Id, v.FullName, slots.Distinct().Order().ToList()));
        }
        return result;
    }

    /// <summary>Uygunsa null, değilse kullanıcıya gösterilecek neden. Hizmet süresi çakışma hesabına dahildir.</summary>
    public async Task<string?> ValidateAsync(int vetId, int serviceId, DateTime start, int? excludeId = null)
    {
        var svc = await db.Services.AsNoTracking().Include(s => s.Clinic).FirstOrDefaultAsync(s => s.Id == serviceId);
        var vet = await db.Veterinarians.AsNoTracking().Include(v => v.Availabilities).Include(v => v.Services)
            .FirstOrDefaultAsync(v => v.Id == vetId);
        if (svc?.Clinic == null || vet == null) return "Hekim veya hizmet bulunamadı.";
        if (!vet.Services.Any(s => s.Id == serviceId)) return "Seçilen hekim bu hizmeti vermiyor.";
        if (start < DateTime.Now) return "Geçmiş bir zamana randevu alınamaz.";

        var end = start.AddMinutes(svc.DurationMinutes);
        int sm = start.Hour * 60 + start.Minute, em = sm + svc.DurationMinutes;
        if (em > 24 * 60) return "Randevu gün sınırını aşıyor.";

        if (sm < Minutes(svc.Clinic.OpenTime) || em > Minutes(svc.Clinic.CloseTime))
            return $"Klinik çalışma saatleri {svc.Clinic.OpenTime:HH:mm} - {svc.Clinic.CloseTime:HH:mm} arasındadır; " +
                   $"{svc.DurationMinutes} dk süren bu hizmet o saatte sığmıyor.";

        if (!vet.Availabilities.Any(a => a.Day == start.DayOfWeek && sm >= Minutes(a.Start) && em <= Minutes(a.End)))
            return $"{vet.FullName} bu gün/saat aralığında ({start:HH:mm}-{end:HH:mm}) müsait değil.";

        var active = ActiveStatuses;
        var ex = excludeId ?? -1;
        var clash = await db.Appointments.AsNoTracking()
            .Where(a => a.VeterinarianId == vetId && a.Id != ex && active.Contains(a.Status) && start < a.End && end > a.Start)
            .Select(a => new { a.Start, a.End }).FirstOrDefaultAsync();
        if (clash != null)
            return $"{vet.FullName}'in {clash.Start:HH:mm}-{clash.End:HH:mm} arasında başka bir randevusu var (çakışma).";
        return null;
    }
}
