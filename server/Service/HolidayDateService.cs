using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using Infra;
using LinqToDB;
using Service.RequestDtos;
using Service.Utils;

namespace Service;

public class HolidayDateService(
    MyDatabaseConnection db,
    HttpClient httpClient)
{
    private static readonly SemaphoreSlim ImportLock = new(1, 1);
    
    // Call public holiday API
    public async Task EnsurePublicHolidaysAsync(
        DateOnly startDate, 
        DateOnly endDate)
    {
        if (startDate == default ||
            endDate == default ||
            endDate < startDate)
            throw new ValidationException("Invalid holiday date range");

        for (int year = startDate.Year; year <= endDate.Year; year++)
        {
            if (db.PublicHolidayImportYears.Any(y => y.Year == year))
                continue;

            await ImportLock.WaitAsync();

            try
            {
                if (db.PublicHolidayImportYears.Any(y => y.Year == year))
                    continue;

                // Community v4 only serves the current and upcoming years.
                // Older years use v3 until its announced retirement.
                List<NagerHolidayResponse>? holidays;
                if (year < DanishDate.Today().Year)
                {
                    var historical = await httpClient.GetFromJsonAsync<List<NagerV3HolidayResponse>>(
                        $"https://date.nager.at/api/v3/PublicHolidays/{year}/DK");

                    holidays = historical?.Select(h => new NagerHolidayResponse(
                        h.Date, h.Name, h.Global, h.Types)).ToList();
                }
                else
                {
                    holidays = await httpClient.GetFromJsonAsync<List<NagerHolidayResponse>>(
                        $"https://nagerholidays.com/api/v4/Holidays/DK/{year}");
                }

                if (holidays is null)
                    throw new ValidationException($"Could not retrieve Danish public holidays for {year}");

                var publicHolidays = holidays
                    .Where(h =>
                        h.NationalHoliday &&
                        h.HolidayTypes.Contains("Public"))
                    .ToList();

                if (publicHolidays.Count == 0)
                    throw new ValidationException($"No Danish public holidays found for {year}");

                using var transaction = db.BeginTransaction();

                foreach (var holiday in publicHolidays)
                {
                    bool exists = db.HolidayDates.Any(h =>
                        h.Date == holiday.Date &&
                        h.Type == "Public");

                    if (exists)
                        continue;

                    db.Insert(new HolidayDate
                    {
                        HolidayDateId = Guid.NewGuid().ToString(),
                        Date = holiday.Date,
                        Name = holiday.Name,
                        Type = "Public"
                    });
                }

                db.Insert(new PublicHolidayImportYear
                {
                    Year = year,
                    ImportedAtUtc = DateTime.UtcNow
                });

                transaction.Commit();
            }
            catch (HttpRequestException ex)
            {
                throw new ValidationException($"Could not retrieve Danish public holidays for {year}", ex);
            }
            catch (TaskCanceledException ex)
            {
                throw new ValidationException($"Public holiday retrieval timed out for {year}", ex);
            }
            finally
            {
                ImportLock.Release();
            }
        }
    }
    
    public async Task<List<HolidayDateDto>> GetHolidaysAsync(int year)
    {
        if (year < 1 || year > 9999)
            throw new ValidationException("Invalid year");

        var start = new DateOnly(year, 1, 1);
        var end = new DateOnly(year, 12, 31);

        DanishDate.ValidateHolidayDate(start);

        if (end > DanishDate.MaxHolidayDate)
            end = DanishDate.MaxHolidayDate;

        await EnsurePublicHolidaysAsync(start, end);

        return db.HolidayDates
            .Where(h => h.Date >= start && h.Date <= end)
            .OrderBy(h => h.Date)
            .ToList()
            .Select(h => new HolidayDateDto(h))
            .ToList();
    }

    public HolidayDateDto CreateCompanyHoliday(
        CreateCompanyHolidayRequestDto dto)
    {
        if (dto.Date == default)
            throw new ValidationException("Date is required");

        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ValidationException("Name is required");

        if (db.HolidayDates.Any(h => h.Date == dto.Date && h.Type == "Company"))
            throw new ValidationException("Company holiday already exists on this date");

        var holiday = new HolidayDate
        {
            HolidayDateId = Guid.NewGuid().ToString(),
            Date = dto.Date,
            Name = dto.Name.Trim(),
            Type = "Company"
        };
        db.Insert(holiday);

        return new HolidayDateDto(holiday);

    }

    public HolidayDateDto UpdateCompanyHoliday(string id, UpdateCompanyHolidayRequestDto dto)
    {
        var holiday = db.HolidayDates
            .FirstOrDefault(h => h.HolidayDateId == id);

        if (holiday is null || holiday.Type != "Company" )
            throw new ValidationException("Company holiday not found");

        if (dto.Date == default)
            throw new ValidationException("Date is required");

        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ValidationException("Name is required");

        if (db.HolidayDates.Any(h =>
                h.Date == dto.Date &&
                h.Type == "Company" &&
                h.HolidayDateId != id))
            throw new ValidationException("Company holiday already exists on this date");

        holiday.Date = dto.Date;
        holiday.Name = dto.Name.Trim();

        db.Update(holiday);

        return new HolidayDateDto(holiday);
    }

    public void DeleteCompanyHoliday(string id)
    {
        var holiday = db.HolidayDates
            .FirstOrDefault(h => h.HolidayDateId == id);

        if (holiday is null|| holiday.Type != "Company")
            throw new ValidationException("Company holiday not found");

        db.Delete(holiday);
    }

    public bool IsNonWorkingDay(DateOnly date)
    {
        if (!db.PublicHolidayImportYears.Any(y => y.Year == date.Year))
             throw new ValidationException($"Public holidays for {date.Year} have not been loaded");
        
        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return true;

        return db.HolidayDates.Any(h => h.Date == date);
    }
}

public record NagerHolidayResponse(
    DateOnly Date, 
    string Name, 
    bool NationalHoliday, 
    string[] HolidayTypes);

// Older Nager.Date v3 uses 'global' and 'types', unlike Community v4.
public record NagerV3HolidayResponse(
    DateOnly Date,
    string Name,
    bool Global,
    string[] Types);
