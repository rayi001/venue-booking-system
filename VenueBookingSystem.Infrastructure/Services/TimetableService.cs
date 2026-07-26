using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Domain.Entities;
using VenueBookingSystem.Infrastructure.Data;

namespace VenueBookingSystem.Infrastructure.Services
{
    public class TimetableService : ITimetableService
    {
        private readonly ApplicationDbContext _context;

        public TimetableService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<UploadTimetableResultDto> UploadTimetableCsvAsync(Stream stream)
        {
            var result = new UploadTimetableResultDto();
            using var reader = new StreamReader(stream);

            int lineNumber = 0;
            string? headerLine = await reader.ReadLineAsync(); // Skip header
            if (headerLine == null)
            {
                result.Errors.Add("Uploaded CSV file is empty.");
                return result;
            }

            var venues = await _context.Venues.ToListAsync();
            var venueMap = venues.ToDictionary(v => v.Code.Trim().ToLower(), v => v.Id, StringComparer.OrdinalIgnoreCase);
            var venueNameMap = venues.ToDictionary(v => v.Name.Trim().ToLower(), v => v.Id, StringComparer.OrdinalIgnoreCase);

            var entriesToAdd = new List<TimetableEntry>();

            while (!reader.EndOfStream)
            {
                lineNumber++;
                string? line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;

                result.TotalRows++;
                var parts = line.Split(',');

                if (parts.Length < 5)
                {
                    result.Errors.Add($"Line {lineNumber}: Insufficient columns. Expected RoomCode, DayOfWeek, StartTime, EndTime, CourseCode.");
                    continue;
                }

                string roomKey = parts[0].Trim().ToLower();
                Guid venueId = Guid.Empty;

                if (venueMap.ContainsKey(roomKey)) venueId = venueMap[roomKey];
                else if (venueNameMap.ContainsKey(roomKey)) venueId = venueNameMap[roomKey];

                if (venueId == Guid.Empty)
                {
                    result.Errors.Add($"Line {lineNumber}: Room '{parts[0]}' not found in system.");
                    continue;
                }

                if (!Enum.TryParse<DayOfWeek>(parts[1].Trim(), true, out var dayOfWeek))
                {
                    result.Errors.Add($"Line {lineNumber}: Invalid DayOfWeek '{parts[1]}'. Expected Monday, Tuesday, etc.");
                    continue;
                }

                if (!TimeSpan.TryParse(parts[2].Trim(), out var startTime))
                {
                    result.Errors.Add($"Line {lineNumber}: Invalid StartTime '{parts[2]}'. Format should be HH:mm.");
                    continue;
                }

                if (!TimeSpan.TryParse(parts[3].Trim(), out var endTime))
                {
                    result.Errors.Add($"Line {lineNumber}: Invalid EndTime '{parts[3]}'. Format should be HH:mm.");
                    continue;
                }

                string courseCode = parts[4].Trim();
                string description = parts.Length > 5 ? parts[5].Trim() : string.Empty;
                string lecturerName = parts.Length > 6 ? parts[6].Trim() : string.Empty;

                entriesToAdd.Add(new TimetableEntry
                {
                    Id = Guid.NewGuid(),
                    VenueId = venueId,
                    DayOfWeek = dayOfWeek,
                    StartTime = startTime,
                    EndTime = endTime,
                    CourseCode = courseCode,
                    Description = description,
                    LecturerName = lecturerName,
                    CreatedAt = DateTime.UtcNow
                });

                result.ImportedRows++;
            }

            if (entriesToAdd.Count > 0)
            {
                await _context.TimetableEntries.AddRangeAsync(entriesToAdd);
                await _context.SaveChangesAsync();
            }

            return result;
        }

        public async Task<List<TimetableEntryDto>> GetTimetableForVenueAsync(Guid venueId)
        {
            var entries = await _context.TimetableEntries
                .Include(t => t.Venue)
                .Where(t => t.VenueId == venueId)
                .OrderBy(t => t.DayOfWeek)
                .ThenBy(t => t.StartTime)
                .ToListAsync();

            return entries.Select(MapToDto).ToList();
        }

        public async Task<List<TimetableEntryDto>> GetAllTimetableEntriesAsync()
        {
            var entries = await _context.TimetableEntries
                .Include(t => t.Venue)
                .OrderBy(t => t.Venue.Name)
                .ThenBy(t => t.DayOfWeek)
                .ThenBy(t => t.StartTime)
                .ToListAsync();

            return entries.Select(MapToDto).ToList();
        }

        private static TimetableEntryDto MapToDto(TimetableEntry t)
        {
            return new TimetableEntryDto
            {
                Id = t.Id,
                VenueId = t.VenueId,
                VenueName = t.Venue?.Name ?? string.Empty,
                DayOfWeek = t.DayOfWeek.ToString(),
                StartTime = t.StartTime,
                EndTime = t.EndTime,
                CourseCode = t.CourseCode,
                Description = t.Description,
                LecturerName = t.LecturerName
            };
        }
    }
}
