using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

public static class Msg
{
    public const string Req = "{0} zorunludur";
    public const string Len = "{0} en fazla {1} karakter olabilir";
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Vet = "Veteriner";
    public const string Member = "Uye";
    public const string AdminOrMember = "Admin,Uye";
}

public enum AppointmentStatus { Bekliyor, Onaylandi, Reddedildi, Tamamlandi }

public class AppUser : IdentityUser
{
    [StringLength(100)] public string FullName { get; set; } = "";
    /// <summary>MCP / API için kişisel erişim token'ının SHA-256 özeti (düz token saklanmaz).</summary>
    public string? ApiTokenHash { get; set; }
    public List<Pet> Pets { get; set; } = [];
}

public class Clinic
{
    public int Id { get; set; }
    [Required(ErrorMessage = Msg.Req), StringLength(100, ErrorMessage = Msg.Len), Display(Name = "Klinik adı")]
    public string Name { get; set; } = "";
    [StringLength(250, ErrorMessage = Msg.Len), Display(Name = "Adres")]
    public string? Address { get; set; }
    [Phone(ErrorMessage = "Geçerli bir telefon giriniz"), StringLength(20), Display(Name = "Telefon")]
    public string? Phone { get; set; }
    [Display(Name = "Açılış saati")] public TimeOnly OpenTime { get; set; } = new(9, 0);
    [Display(Name = "Kapanış saati")] public TimeOnly CloseTime { get; set; } = new(18, 0);
    public List<Service> Services { get; set; } = [];
    public List<Veterinarian> Veterinarians { get; set; } = [];
}

public class Service
{
    public int Id { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz"), Display(Name = "Klinik")]
    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }
    [Required(ErrorMessage = Msg.Req), StringLength(100, ErrorMessage = Msg.Len), Display(Name = "Hizmet adı")]
    public string Name { get; set; } = "";
    [Range(5, 480, ErrorMessage = "Süre 5 - 480 dakika arasında olmalıdır"), Display(Name = "Süre (dk)")]
    public int DurationMinutes { get; set; } = 30;
    [Range(0, 1000000, ErrorMessage = "Geçerli bir ücret giriniz"), Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }
    public List<Veterinarian> Veterinarians { get; set; } = [];
}

public class Veterinarian
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }
    public string? UserId { get; set; }
    public AppUser? User { get; set; }
    public string FullName { get; set; } = "";
    public string Specialties { get; set; } = "";
    public List<Service> Services { get; set; } = [];
    public List<VetAvailability> Availabilities { get; set; } = [];
    public List<Appointment> Appointments { get; set; } = [];
}

public class VetAvailability
{
    public int Id { get; set; }
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
}

public class Pet
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = "";
    public AppUser? Owner { get; set; }
    public string Name { get; set; } = "";
    public string Species { get; set; } = "";
    public string? Breed { get; set; }
    public DateOnly BirthDate { get; set; }
    public decimal Weight { get; set; }
    public string? PhotoPath { get; set; }
    public List<VaccinationRecord> Vaccinations { get; set; } = [];
    public List<Appointment> Appointments { get; set; } = [];
}

public class VaccinationRecord
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public Pet? Pet { get; set; }
    [Required(ErrorMessage = Msg.Req), StringLength(100, ErrorMessage = Msg.Len), Display(Name = "Aşı adı")]
    public string VaccineName { get; set; } = "";
    [Required(ErrorMessage = Msg.Req), Display(Name = "Yapıldığı tarih")]
    public DateOnly DateGiven { get; set; }
    [Display(Name = "Sonraki doz tarihi")]
    public DateOnly? NextDoseDate { get; set; }
}

public class Appointment
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public Pet? Pet { get; set; }
    public int ServiceId { get; set; }
    public Service? Service { get; set; }
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;
    public string? ExaminationNote { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
