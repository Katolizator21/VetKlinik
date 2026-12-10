using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        // Migration varsa uygula; yoksa (ilk deneme) şemayı oluştur.
        if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync();
        else await db.Database.EnsureCreatedAsync();

        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<AppUser>>();
        var cfg = sp.GetRequiredService<IConfiguration>();

        foreach (var r in new[] { Roles.Admin, Roles.Vet, Roles.Member })
            if (!await roles.RoleExistsAsync(r)) await roles.CreateAsync(new IdentityRole(r));

        // Şartname: Admin / şifre "sau"  (e-postadaki öğrenci numarasını appsettings.json'dan değiştirin)
        await EnsureUser(users, cfg["Seed:AdminEmail"] ?? "ogrencinumarasi@sakarya.edu.tr", "Sistem Yöneticisi", "sau", Roles.Admin);

        if (await db.Clinics.AnyAsync()) return;

        var vu1 = await EnsureUser(users, "vet1@vet.com", "Dr. Ayşe Yılmaz", "vet123", Roles.Vet);
        var vu2 = await EnsureUser(users, "vet2@vet.com", "Dr. Mehmet Kaya", "vet123", Roles.Vet);
        var member = await EnsureUser(users, "uye@vet.com", "Demo Üye", "uye123", Roles.Member);

        var clinic = new Clinic { Name = "Sakarya Veteriner Kliniği", Address = "Adapazarı / Sakarya", Phone = "02640000000", OpenTime = new(9, 0), CloseTime = new(18, 0) };
        var muayene = new Service { Clinic = clinic, Name = "Muayene", DurationMinutes = 30, Price = 500 };
        var asi = new Service { Clinic = clinic, Name = "Aşı", DurationMinutes = 15, Price = 300 };
        var kisir = new Service { Clinic = clinic, Name = "Kısırlaştırma", DurationMinutes = 90, Price = 3500 };
        var dis = new Service { Clinic = clinic, Name = "Diş temizliği", DurationMinutes = 60, Price = 1200 };
        var tras = new Service { Clinic = clinic, Name = "Tıraş ve bakım", DurationMinutes = 45, Price = 400 };
        db.Services.AddRange(muayene, asi, kisir, dis, tras);

        var v1 = new Veterinarian
        {
            Clinic = clinic, UserId = vu1.Id, FullName = "Dr. Ayşe Yılmaz", Specialties = "Küçük hayvan, Cerrahi",
            Services = [muayene, asi, kisir, dis],
            Availabilities = Days(new(9, 0), new(17, 0), DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday)
        };
        var v2 = new Veterinarian
        {
            Clinic = clinic, UserId = vu2.Id, FullName = "Dr. Mehmet Kaya", Specialties = "Egzotik hayvan, Dermatoloji",
            Services = [muayene, asi, dis, tras],
            Availabilities = Days(new(10, 0), new(16, 0), DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday)
        };
        db.Veterinarians.AddRange(v1, v2);

        db.Pets.Add(new Pet
        {
            OwnerId = member.Id, Name = "Pamuk", Species = "Kedi", Breed = "British Shorthair",
            BirthDate = new DateOnly(2022, 3, 15), Weight = 4.2m,
            Vaccinations =
            [
                new() { VaccineName = "Kuduz", DateGiven = new DateOnly(2025, 12, 20), NextDoseDate = new DateOnly(2026, 12, 20) },
                new() { VaccineName = "Karma", DateGiven = new DateOnly(2026, 3, 10), NextDoseDate = new DateOnly(2027, 3, 10) }
            ]
        });
        await db.SaveChangesAsync();
    }

    static List<VetAvailability> Days(TimeOnly s, TimeOnly e, params DayOfWeek[] days) =>
        days.Select(d => new VetAvailability { Day = d, Start = s, End = e }).ToList();

    static async Task<AppUser> EnsureUser(UserManager<AppUser> um, string email, string name, string pw, string role)
    {
        var u = await um.FindByEmailAsync(email);
        if (u != null) return u;
        u = new AppUser { UserName = email, Email = email, FullName = name, EmailConfirmed = true };
        var r = await um.CreateAsync(u, pw);
        if (!r.Succeeded) throw new Exception(string.Join("; ", r.Errors.Select(e => e.Description)));
        await um.AddToRoleAsync(u, role);
        return u;
    }
}
