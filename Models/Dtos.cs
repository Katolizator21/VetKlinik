namespace VetKlinik.Models;

public record VetDto(int Id, string FullName, string Specialties, string Clinic, List<string> Services);
public record ServiceDto(int Id, string Name, string Clinic, int DurationMinutes, decimal Price);
public record SlotVetDto(int VetId, string FullName, List<string> Slots);
public record VaccinationDto(int Id, string VaccineName, DateOnly DateGiven, DateOnly? NextDoseDate);
public record VaccinationScheduleDto(int PetId, string PetName, List<VaccinationDto> History, List<VaccinationDto> Upcoming, List<VaccinationDto> Overdue);
public record ServiceReportDto(string Service, int AppointmentCount, decimal Revenue);
public record AppointmentDto(int Id, string Pet, string Service, string Vet, DateTime Start, DateTime End,
                             int DurationMinutes, decimal Price, string Status, string? ExaminationNote);
public record CreateAppointmentRequest(int PetId, int ServiceId, int VeterinarianId, DateTime Start);
