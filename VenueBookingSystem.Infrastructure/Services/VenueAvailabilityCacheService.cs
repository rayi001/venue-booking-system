using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Infrastructure.Data;

namespace VenueBookingSystem.Infrastructure.Services
{
    public class VenueAvailabilityCacheService : IVenueAvailabilityCacheService
    {
        private readonly IMemoryCache _memoryCache;
        private readonly ApplicationDbContext _context;
        private static readonly TimeSpan DefaultCacheDuration = TimeSpan.FromMinutes(30);

        public VenueAvailabilityCacheService(IMemoryCache memoryCache, ApplicationDbContext context)
        {
            _memoryCache = memoryCache;
            _context = context;
        }

        public async Task<DailyAvailabilityResult> GetDailyAvailabilityAsync(VenueFilterRequest? filter = null)
        {
            filter ??= new VenueFilterRequest();

            var targetDate = filter.Date?.Date ?? DateTime.UtcNow.Date;
            var cacheKey = $"daily_venue_avail_{targetDate:yyyyMMdd}";

            if (_memoryCache.TryGetValue(cacheKey, out DailyAvailabilityResult? cachedResult) && cachedResult != null)
            {
                cachedResult.IsCacheHit = true;
                return cachedResult;
            }

            var freshResult = await ComputeDailyAvailabilityAsync(targetDate);
            freshResult.IsCacheHit = false;
            freshResult.CachedAt = DateTime.UtcNow;

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(DefaultCacheDuration)
                .SetSlidingExpiration(TimeSpan.FromMinutes(10));

            _memoryCache.Set(cacheKey, freshResult, cacheOptions);

            return freshResult;
        }

        public void InvalidateCache(Guid? venueId = null, DateTime? date = null)
        {
            if (date.HasValue)
            {
                var cacheKey = $"daily_venue_avail_{date.Value.Date:yyyyMMdd}";
                _memoryCache.Remove(cacheKey);
            }
            else
            {
                // Invalidate recent 14 days of availability cache
                var today = DateTime.UtcNow.Date;
                for (int i = -2; i <= 14; i++)
                {
                    var d = today.AddDays(i);
                    var cacheKey = $"daily_venue_avail_{d:yyyyMMdd}";
                    _memoryCache.Remove(cacheKey);
                }
            }
        }

        private async Task<DailyAvailabilityResult> ComputeDailyAvailabilityAsync(DateTime targetDate)
        {
            var dayOfWeek = targetDate.DayOfWeek;
            var startOfDay = targetDate.Date;
            var endOfDay = targetDate.Date.AddDays(1);

            var venues = await _context.Venues
                .AsNoTracking()
                .OrderBy(v => v.Name)
                .ToListAsync();

            var bookings = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.User)
                .Where(b => b.Status == "Confirmed" 
                    && b.StartTime < endOfDay 
                    && b.EndTime > startOfDay)
                .ToListAsync();

            var timetables = await _context.TimetableEntries
                .AsNoTracking()
                .Where(t => t.DayOfWeek == dayOfWeek)
                .ToListAsync();

            var venueList = new List<DailyVenueAvailabilityDto>();

            foreach (var v in venues)
            {
                var imageUrls = new List<string>();
                if (!string.IsNullOrEmpty(v.ImageUrls))
                {
                    try
                    {
                        imageUrls = JsonSerializer.Deserialize<List<string>>(v.ImageUrls) ?? new List<string>();
                    }
                    catch { }
                }

                var venueBookings = bookings.Where(b => b.VenueId == v.Id).ToList();
                var venueTimetables = timetables.Where(t => t.VenueId == v.Id).ToList();

                var slots = new List<HourlySlotDto>();
                int availableCount = 0;

                // 12 slots from 08:00 to 20:00
                for (int hour = 8; hour < 20; hour++)
                {
                    var slotStart = new TimeSpan(hour, 0, 0);
                    var slotEnd = new TimeSpan(hour + 1, 0, 0);
                    var slotLabel = $"{hour:D2}:00 - {(hour + 1):D2}:00";

                    bool isAvailable = true;
                    string statusReason = "Available";
                    string? bookedBy = null;

                    if (v.IsUnderMaintenance)
                    {
                        isAvailable = false;
                        statusReason = "Maintenance";
                    }
                    else
                    {
                        // Check timetable conflict
                        var ttConflict = venueTimetables.FirstOrDefault(t => t.StartTime < slotEnd && t.EndTime > slotStart);
                        if (ttConflict != null)
                        {
                            isAvailable = false;
                            statusReason = $"Timetable: {ttConflict.CourseCode}";
                        }
                        else
                        {
                            // Check booking conflict
                            var dtSlotStart = targetDate.Add(slotStart);
                            var dtSlotEnd = targetDate.Add(slotEnd);
                            var bookingConflict = venueBookings.FirstOrDefault(b => b.StartTime < dtSlotEnd && b.EndTime > dtSlotStart);
                            if (bookingConflict != null)
                            {
                                isAvailable = false;
                                statusReason = "Booked";
                                bookedBy = bookingConflict.User != null ? $"{bookingConflict.User.FirstName} {bookingConflict.User.LastName}".Trim() : (bookingConflict.User?.Email ?? "User");
                            }
                        }
                    }

                    if (isAvailable) availableCount++;

                    slots.Add(new HourlySlotDto
                    {
                        SlotLabel = slotLabel,
                        StartTime = slotStart,
                        EndTime = slotEnd,
                        IsAvailable = isAvailable,
                        StatusReason = statusReason,
                        BookedBy = bookedBy
                    });
                }

                int totalSlots = slots.Count;
                double availPct = totalSlots > 0 ? (availableCount * 100.0 / totalSlots) : 0;

                venueList.Add(new DailyVenueAvailabilityDto
                {
                    VenueId = v.Id,
                    VenueName = v.Name,
                    VenueCode = v.Code,
                    Location = v.Location,
                    Type = v.Type,
                    Capacity = v.Capacity,
                    IsUnderMaintenance = v.IsUnderMaintenance,
                    CoverImageUrl = imageUrls.FirstOrDefault(),
                    Date = targetDate,
                    TotalSlots = totalSlots,
                    AvailableSlots = availableCount,
                    AvailabilityPercentage = Math.Round(availPct, 1),
                    HourlySlots = slots
                });
            }

            return new DailyAvailabilityResult
            {
                Date = targetDate,
                IsCacheHit = false,
                CachedAt = DateTime.UtcNow,
                Venues = venueList
            };
        }
    }
}
