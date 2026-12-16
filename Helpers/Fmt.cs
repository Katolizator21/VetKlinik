using System.Globalization;
using VetKlinik.Models;

namespace VetKlinik.Helpers;

public static class Fmt
{
    static readonly CultureInfo TR = new("tr-TR");
    public static string TL(this decimal d) => d.ToString("N2", TR) + " ₺";
    public static string Tarih(this DateTime d) => d.ToString("dd.MM.yyyy HH:mm", TR);
    public static string Tarih(this DateOnly d) => d.ToString("dd.MM.yyyy", TR);
    public static string Saat(this TimeOnly t) => t.ToString("HH:mm", TR);
    public static string Gun(this DayOfWeek d) => TR.DateTimeFormat.GetDayName(d);

    public static string Badge(this AppointmentStatus s) => s switch
    {
        AppointmentStatus.Bekliyor => "bg-warning text-dark",
        AppointmentStatus.Onaylandi => "bg-success",
        AppointmentStatus.Reddedildi => "bg-danger",
        _ => "bg-secondary"
    };

    public static string Durum(this AppointmentStatus s) => s switch
    {
        AppointmentStatus.Bekliyor => "Bekliyor",
        AppointmentStatus.Onaylandi => "Onaylandı",
        AppointmentStatus.Reddedildi => "Reddedildi",
        _ => "Tamamlandı"
    };

    public static string Yas(this DateOnly b)
    {
        var t = DateOnly.FromDateTime(DateTime.Today);
        int y = t.Year - b.Year, m = t.Month - b.Month;
        if (t.Day < b.Day) m--;
        if (m < 0) { y--; m += 12; }
        return y > 0 ? $"{y} yıl {m} ay" : $"{m} ay";
    }
}
