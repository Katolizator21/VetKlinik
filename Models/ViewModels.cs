using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.Models;

public class LoginVm
{
    [Required(ErrorMessage = Msg.Req), EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz"), Display(Name = "E-posta")]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = Msg.Req), DataType(DataType.Password), Display(Name = "Şifre")]
    public string Password { get; set; } = "";
    [Display(Name = "Beni hatırla")] public bool RememberMe { get; set; }
}

public class RegisterVm
{
    [Required(ErrorMessage = Msg.Req), StringLength(100, ErrorMessage = Msg.Len), Display(Name = "Ad soyad")]
    public string FullName { get; set; } = "";
    [Required(ErrorMessage = Msg.Req), EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz"), Display(Name = "E-posta")]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = Msg.Req), StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır"), DataType(DataType.Password), Display(Name = "Şifre")]
    public string Password { get; set; } = "";
    [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor"), DataType(DataType.Password), Display(Name = "Şifre tekrar")]
    public string ConfirmPassword { get; set; } = "";
}

public class PetFormVm
{
    public int Id { get; set; }
    [Required(ErrorMessage = Msg.Req), StringLength(50, ErrorMessage = Msg.Len), Display(Name = "Adı")]
    public string Name { get; set; } = "";
    [Required(ErrorMessage = Msg.Req), StringLength(50, ErrorMessage = Msg.Len), Display(Name = "Türü (kedi, köpek...)")]
    public string Species { get; set; } = "";
    [StringLength(50, ErrorMessage = Msg.Len), Display(Name = "Irkı")]
    public string? Breed { get; set; }
    [Required(ErrorMessage = Msg.Req), Display(Name = "Doğum tarihi")]
    public DateOnly? BirthDate { get; set; }
    [Range(0.01, 500, ErrorMessage = "Kilo 0.01 - 500 kg arasında olmalıdır"), Display(Name = "Kilo (kg)")]
    public decimal Weight { get; set; }
    [Display(Name = "Fotoğraf (isteğe bağlı)")] public IFormFile? Photo { get; set; }
    public string? PhotoPath { get; set; }
    [Display(Name = "Sahibi")] public string? OwnerId { get; set; }
    public List<SelectListItem> Owners { get; set; } = [];
}

public class AppointmentFormVm
{
    public int Id { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz"), Display(Name = "Evcil hayvan")]
    public int PetId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz"), Display(Name = "Hizmet")]
    public int ServiceId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Hekim seçiniz"), Display(Name = "Hekim")]
    public int VeterinarianId { get; set; }
    [Required(ErrorMessage = "Tarih seçiniz"), Display(Name = "Tarih")]
    public DateOnly? Date { get; set; }
    [Required(ErrorMessage = "Saat seçiniz")] public string? Time { get; set; }
    public List<SelectListItem> Pets { get; set; } = [];
    public List<SelectListItem> Services { get; set; } = [];
}

public class DayRow
{
    public DayOfWeek Day { get; set; }
    public bool Enabled { get; set; }
    public TimeOnly Start { get; set; } = new(9, 0);
    public TimeOnly End { get; set; } = new(17, 0);
}

public record ServiceOption(int Id, string Text);

public class VetFormVm
{
    public int Id { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz"), Display(Name = "Klinik")]
    public int ClinicId { get; set; }
    [Required(ErrorMessage = Msg.Req), StringLength(100, ErrorMessage = Msg.Len), Display(Name = "Ad soyad")]
    public string FullName { get; set; } = "";
    [Required(ErrorMessage = Msg.Req), StringLength(200, ErrorMessage = Msg.Len), Display(Name = "Uzmanlık alanları")]
    public string Specialties { get; set; } = "";
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz"), Display(Name = "Giriş e-postası")]
    public string? Email { get; set; }
    [DataType(DataType.Password), Display(Name = "Şifre")]
    public string? Password { get; set; }
    public List<int> ServiceIds { get; set; } = [];
    public List<DayRow> Days { get; set; } = [];
    public List<SelectListItem> Clinics { get; set; } = [];
    public List<ServiceOption> AllServices { get; set; } = [];
}
