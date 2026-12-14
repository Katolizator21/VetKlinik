using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class ReportService(AppDbContext db)
{
    /// <summary>Hizmet türüne göre randevu sayısı ve ciro (onaylı + tamamlanan randevular).</summary>
    public async Task<List<ServiceReportDto>> ByServiceAsync(DateOnly? from, DateOnly? to)
    {
        var q = db.Appointments.AsNoTracking()
            .Where(a => a.Status == AppointmentStatus.Onaylandi || a.Status == AppointmentStatus.Tamamlandi);
        if (from != null) { var f = from.Value.ToDateTime(TimeOnly.MinValue); q = q.Where(a => a.Start >= f); }
        if (to != null) { var t = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); q = q.Where(a => a.Start < t); }

        // SQLite decimal toplamını sunucuda yapamaz; küçük projeksiyonu çekip bellekte (LINQ to Objects) grupluyoruz.
        var rows = await q.Select(a => new { Name = a.Service!.Name, a.Price }).ToListAsync();
        return rows.GroupBy(r => r.Name)
            .Select(g => new ServiceReportDto(g.Key, g.Count(), g.Sum(x => x.Price)))
            .OrderByDescending(x => x.Revenue).ToList();
    }
}
