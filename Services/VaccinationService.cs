using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class VaccinationService(AccessScope scope)
{
    public async Task<Result<VaccinationScheduleDto>> GetScheduleAsync(int petId)
    {
        var pet = await (await scope.PetsAsync()).AsNoTracking().Include(p => p.Vaccinations).FirstOrDefaultAsync(p => p.Id == petId);
        return pet == null
            ? Result<VaccinationScheduleDto>.Fail(Err.NotFound, "Evcil hayvan bulunamadı.")
            : Result<VaccinationScheduleDto>.Success(Build(pet));
    }

    public async Task<Result<VaccinationScheduleDto>> GetScheduleByNameAsync(string name)
    {
        var q = (await scope.PetsAsync()).Include(p => p.Vaccinations);
        var (pet, err) = await AccessScope.FindByNameAsync(q, name);
        return pet == null
            ? Result<VaccinationScheduleDto>.Fail(Err.NotFound, err!)
            : Result<VaccinationScheduleDto>.Success(Build(pet));
    }

    static VaccinationDto D(VaccinationRecord v) => new(v.Id, v.VaccineName, v.DateGiven, v.NextDoseDate);

    static VaccinationScheduleDto Build(Pet pet)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var all = pet.Vaccinations;
        var history = all.OrderByDescending(v => v.DateGiven).Select(D).ToList();
        var upcoming = all.Where(v => v.NextDoseDate >= today).OrderBy(v => v.NextDoseDate).Select(D).ToList();
        // Gecikmiş: sonraki doz tarihi geçmiş ve aynı aşıdan daha yeni bir kayıt yok.
        var overdue = all.Where(v => v.NextDoseDate < today &&
                !all.Any(o => o.Id != v.Id && string.Equals(o.VaccineName, v.VaccineName, StringComparison.OrdinalIgnoreCase) && o.DateGiven > v.DateGiven))
            .OrderBy(v => v.NextDoseDate).Select(D).ToList();
        return new VaccinationScheduleDto(pet.Id, pet.Name, history, upcoming, overdue);
    }
}
