using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Helpers;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

/// <summary>MCP araçları: MVC ve REST API ile AYNI servis katmanını kullanır; yalnızca token sahibinin verisini görür.</summary>
[McpServerToolType]
public class VetTools(SchedulingService sched, VaccinationService vacc, AppointmentService appts, AccessScope scope)
{
    static readonly JsonSerializerOptions J = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static string Json(object o) => JsonSerializer.Serialize(o, J);

    [McpServerTool(Name = "hizmetler"), Description("Kliniklerde sunulan hizmetleri (id, süre, ücret) listeler.")]
    public async Task<string> Hizmetler() => Json(await sched.GetServicesAsync());

    [McpServerTool(Name = "evcil_hayvanlarim"), Description("Giriş yapan kullanıcının erişebildiği evcil hayvanları listeler.")]
    public async Task<string> EvcilHayvanlarim()
    {
        var pets = await (await scope.PetsAsync()).AsNoTracking().OrderBy(p => p.Name)
            .Select(p => new { p.Id, p.Name, p.Species, p.Breed }).ToListAsync();
        return pets.Count == 0 ? "Kayıtlı evcil hayvan yok." : Json(pets);
    }

    [McpServerTool(Name = "uygun_saatler"), Description("Verilen hizmet için seçilen tarihte boş olan hekimleri ve başlangıç saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet id'si (hizmetler aracından alınır)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde")] string tarih)
    {
        if (!DateOnly.TryParse(tarih, CultureInfo.InvariantCulture, out var d)) return "Tarih biçimi geçersiz. Örnek: 2026-12-10";
        if (!await sched.ServiceExistsAsync(hizmetId)) return "Hizmet bulunamadı.";
        var r = await sched.GetAvailableAsync(hizmetId, d);
        return r.Count == 0 ? "Bu tarihte bu hizmet için uygun hekim/saat yok." : Json(r);
    }

    [McpServerTool(Name = "asi_takvimi"), Description("Evcil hayvanın geçmiş, yaklaşan ve gecikmiş aşılarını döner.")]
    public async Task<string> AsiTakvimi([Description("Evcil hayvanın adı, örn. Pamuk")] string hayvanAdi)
    {
        var r = await vacc.GetScheduleByNameAsync(hayvanAdi);
        return r.Ok ? Json(r.Data!) : r.Message!;
    }

    [McpServerTool(Name = "randevu_olustur"),
     Description("'Bekliyor' durumunda randevu oluşturur. Çakışma veya uygunsuzluk varsa nedenini açıklar. Onay hekim/admin tarafından verilir.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı")] string hayvanAdi,
        [Description("Hizmet id'si")] int hizmetId,
        [Description("Hekim id'si (uygun_saatler sonucundaki vetId)")] int hekimId,
        [Description("Başlangıç, yyyy-MM-dd HH:mm biçiminde")] string baslangic)
    {
        if (!DateTime.TryParseExact(baslangic, ["yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            return "Başlangıç biçimi geçersiz. Örnek: 2026-12-10 10:30";

        var (pet, err) = await AccessScope.FindByNameAsync(scope.PetsWritable(), hayvanAdi);
        if (pet == null) return err!;

        var r = await appts.CreateAsync(new CreateAppointmentRequest(pet.Id, hizmetId, hekimId, start));
        if (!r.Ok) return "Randevu oluşturulamadı: " + r.Message;

        var a = await appts.GetAsync(r.Data!.Id);
        return $"Randevu talebi oluşturuldu (No: {a!.Id}, durum: Bekliyor). {a.Pet!.Name} - {a.Service!.Name} - {a.Veterinarian!.FullName} - " +
               $"{a.Start.Tarih()} ({a.DurationMinutes} dk, {a.Price.TL()}). Hekim/admin onayını bekliyor.";
    }

    [McpServerTool(Name = "randevularim"), Description("Kullanıcının erişebildiği randevuları listeler.")]
    public async Task<string> Randevularim()
    {
        var list = (await appts.ListAsync()).Select(AppointmentService.ToDto).ToList();
        return list.Count == 0 ? "Randevu yok." : Json(list);
    }
}
