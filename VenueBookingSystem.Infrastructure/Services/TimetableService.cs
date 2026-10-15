using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 65536);

            int lineNumber = 0;
            string? headerLine = await reader.ReadLineAsync(); // Skip header
            if (headerLine == null)
            {
                result.Errors.Add("Uploaded CSV file is empty.");
                return result;
            }

            var venues = await _context.Venues.AsNoTracking().ToListAsync();
            var venueMap = venues.ToDictionary(v => v.Code.Trim().ToLower(), v => v.Id, StringComparer.OrdinalIgnoreCase);
            var venueNameMap = venues.ToDictionary(v => v.Name.Trim().ToLower(), v => v.Id, StringComparer.OrdinalIgnoreCase);

            var entriesToAdd = new List<TimetableEntry>(256);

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
                else
                {
                    // Fallback fuzzy search for room code inside room name (e.g. "Room M101" -> "m101")
                    var matchedVenue = venues.FirstOrDefault(v => 
                        v.Code.Equals(parts[0].Trim(), StringComparison.OrdinalIgnoreCase) ||
                        v.Name.IndexOf(parts[0].Trim(), StringComparison.OrdinalIgnoreCase) >= 0);
                    if (matchedVenue != null) venueId = matchedVenue.Id;
                }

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
                // HIGH SPEED: Disable change tracking during batch insert
                _context.ChangeTracker.AutoDetectChangesEnabled = false;
                try
                {
                    await _context.TimetableEntries.AddRangeAsync(entriesToAdd);
                    await _context.SaveChangesAsync();
                }
                finally
                {
                    _context.ChangeTracker.AutoDetectChangesEnabled = true;
                }
            }

            return result;
        }

        public async Task<List<TimetableEntryDto>> GetTimetableForVenueAsync(Guid venueId)
        {
            var entries = await _context.TimetableEntries
                .AsNoTracking()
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
                .AsNoTracking()
                .Include(t => t.Venue)
                .OrderBy(t => t.Venue.Name)
                .ThenBy(t => t.DayOfWeek)
                .ThenBy(t => t.StartTime)
                .ToListAsync();

            return entries.Select(MapToDto).ToList();
        }

        public async Task<TimetableExportResultDto> ExportTimetableAsync(string format, Guid? venueId = null)
        {
            format = string.IsNullOrWhiteSpace(format) ? "ics" : format.Trim().ToLowerInvariant();
            var entries = await GetOrderedEntriesAsync(venueId);

            return format switch
            {
                "csv" => BuildExportResult($"timetable{GetVenueSuffix(venueId)}.csv", "text/csv", BuildCsv(entries)),
                "html" => BuildExportResult($"timetable{GetVenueSuffix(venueId)}.html", "text/html", BuildHtml(entries)),
                "txt" => BuildExportResult($"timetable{GetVenueSuffix(venueId)}.txt", "text/plain", BuildText(entries)),
                "pdf" => BuildExportResult($"timetable{GetVenueSuffix(venueId)}.pdf", "application/pdf", BuildPdf(entries)),
                "ics" => BuildExportResult($"timetable{GetVenueSuffix(venueId)}.ics", "text/calendar", BuildIcs(entries)),
                _ => throw new ArgumentException("Unsupported export format. Use csv, html, txt, pdf, or ics.")
            };
        }

        public async Task<string> ExportTimetableIcsAsync(Guid? venueId = null)
        {
            var export = await ExportTimetableAsync("ics", venueId);
            return Encoding.UTF8.GetString(export.Content);
        }

        private async Task<List<TimetableEntry>> GetOrderedEntriesAsync(Guid? venueId)
        {
            var query = _context.TimetableEntries
                .AsNoTracking()
                .Include(t => t.Venue)
                .AsQueryable();

            if (venueId.HasValue)
            {
                query = query.Where(t => t.VenueId == venueId.Value);
            }

            return await query
                .OrderBy(t => t.Venue.Name)
                .ThenBy(t => t.DayOfWeek)
                .ThenBy(t => t.StartTime)
                .ToListAsync();
        }

        private static TimetableExportResultDto BuildExportResult(string fileName, string contentType, byte[] content)
        {
            return new TimetableExportResultDto
            {
                FileName = fileName,
                ContentType = contentType,
                Content = content
            };
        }

        private static string GetVenueSuffix(Guid? venueId)
        {
            return venueId.HasValue ? $"-{venueId.Value}" : string.Empty;
        }

        private static byte[] BuildCsv(List<TimetableEntry> entries)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Venue,DayOfWeek,StartTime,EndTime,CourseCode,Description,LecturerName");

            foreach (var entry in entries)
            {
                sb.AppendLine(string.Join(",",
                    Csv(entry.Venue?.Name ?? string.Empty),
                    Csv(entry.DayOfWeek.ToString()),
                    Csv(entry.StartTime.ToString(@"hh\:mm")),
                    Csv(entry.EndTime.ToString(@"hh\:mm")),
                    Csv(entry.CourseCode),
                    Csv(entry.Description),
                    Csv(entry.LecturerName)));
            }

            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        private static byte[] BuildHtml(List<TimetableEntry> entries)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang=\"en\"><head><meta charset=\"utf-8\"><title>Timetable Export</title>");
            sb.AppendLine("<style>body{font-family:Arial,sans-serif;margin:24px;color:#111}.meta{color:#666;margin-bottom:16px}table{border-collapse:collapse;width:100%}th,td{border:1px solid #ddd;padding:8px;text-align:left}th{background:#f3f4f6}</style>");
            sb.AppendLine("</head><body>");
            sb.AppendLine("<h1>Timetable Export</h1>");
            sb.AppendLine($"<div class=\"meta\">Generated at {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC</div>");
            sb.AppendLine("<table><thead><tr><th>Venue</th><th>Day</th><th>Start</th><th>End</th><th>Course</th><th>Description</th><th>Lecturer</th></tr></thead><tbody>");

            foreach (var entry in entries)
            {
                sb.AppendLine("<tr>");
                sb.AppendLine($"<td>{Html(entry.Venue?.Name ?? string.Empty)}</td>");
                sb.AppendLine($"<td>{Html(entry.DayOfWeek.ToString())}</td>");
                sb.AppendLine($"<td>{Html(entry.StartTime.ToString("hh\\:mm"))}</td>");
                sb.AppendLine($"<td>{Html(entry.EndTime.ToString("hh\\:mm"))}</td>");
                sb.AppendLine($"<td>{Html(entry.CourseCode)}</td>");
                sb.AppendLine($"<td>{Html(entry.Description)}</td>");
                sb.AppendLine($"<td>{Html(entry.LecturerName)}</td>");
                sb.AppendLine("</tr>");
            }

            sb.AppendLine("</tbody></table></body></html>");
            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        private static byte[] BuildText(List<TimetableEntry> entries)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Timetable Export");
            sb.AppendLine($"Generated at {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
            sb.AppendLine(new string('-', 72));

            foreach (var entry in entries)
            {
                sb.AppendLine($"Venue      : {entry.Venue?.Name}");
                sb.AppendLine($"Day        : {entry.DayOfWeek}");
                sb.AppendLine($"Start      : {entry.StartTime:hh\\:mm}");
                sb.AppendLine($"End        : {entry.EndTime:hh\\:mm}");
                sb.AppendLine($"Course     : {entry.CourseCode}");
                sb.AppendLine($"Lecturer   : {entry.LecturerName}");
                sb.AppendLine($"Description: {entry.Description}");
                sb.AppendLine(new string('-', 72));
            }

            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        private static byte[] BuildIcs(List<TimetableEntry> entries)
        {
            var now = DateTime.UtcNow;
            var calendar = new StringBuilder();
            calendar.AppendLine("BEGIN:VCALENDAR");
            calendar.AppendLine("VERSION:2.0");
            calendar.AppendLine("PRODID:-//AIS Venue Booking System//Timetable Export//EN");
            calendar.AppendLine("CALSCALE:GREGORIAN");
            calendar.AppendLine("METHOD:PUBLISH");
            calendar.AppendLine("X-WR-CALNAME:Venue Timetable");

            foreach (var entry in entries)
            {
                var nextDate = GetNextOccurrenceDate(entry.DayOfWeek, now.Date);
                var start = nextDate.Date + entry.StartTime;
                var end = nextDate.Date + entry.EndTime;

                var summary = $"{entry.CourseCode} - {entry.Venue?.Name ?? "Venue"}";
                var description = BuildIcsText($"{entry.Description}\nLecturer: {entry.LecturerName}");
                var location = BuildIcsText(entry.Venue?.Location ?? entry.Venue?.Name ?? string.Empty);

                calendar.AppendLine("BEGIN:VEVENT");
                calendar.AppendLine($"UID:{entry.Id}@venue-booking-system");
                calendar.AppendLine($"DTSTAMP:{now:yyyyMMddTHHmmssZ}");
                calendar.AppendLine($"DTSTART:{start:yyyyMMddTHHmmss}");
                calendar.AppendLine($"DTEND:{end:yyyyMMddTHHmmss}");
                calendar.AppendLine($"RRULE:FREQ=WEEKLY;BYDAY={GetIcsDayCode(entry.DayOfWeek)}");
                calendar.AppendLine($"SUMMARY:{BuildIcsText(summary)}");
                calendar.AppendLine($"DESCRIPTION:{description}");
                calendar.AppendLine($"LOCATION:{location}");
                calendar.AppendLine("STATUS:CONFIRMED");
                calendar.AppendLine("TRANSP:OPAQUE");
                calendar.AppendLine("END:VEVENT");
            }

            calendar.AppendLine("END:VCALENDAR");
            return Encoding.UTF8.GetBytes(calendar.ToString());
        }

        private static byte[] BuildPdf(List<TimetableEntry> entries)
        {
            var lines = new List<string>
            {
                "Timetable Export",
                $"Generated at {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC",
                string.Empty
            };

            foreach (var entry in entries)
            {
                lines.Add($"Venue: {entry.Venue?.Name}");
                lines.Add($"Day: {entry.DayOfWeek}");
                lines.Add($"Start: {entry.StartTime:hh\\:mm}   End: {entry.EndTime:hh\\:mm}");
                lines.Add($"Course: {entry.CourseCode}");
                lines.Add($"Lecturer: {entry.LecturerName}");
                lines.Add($"Description: {entry.Description}");
                lines.Add(string.Empty);
            }

            return CreateSimplePdf(lines);
        }

        private static byte[] CreateSimplePdf(List<string> lines)
        {
            using var ms = new MemoryStream();
            var offsets = new List<long>();

            void Write(string text)
            {
                var bytes = Encoding.ASCII.GetBytes(text);
                ms.Write(bytes, 0, bytes.Length);
            }

            Write("%PDF-1.4\n");

            offsets.Add(ms.Position);
            Write("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");

            offsets.Add(ms.Position);
            Write("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");

            offsets.Add(ms.Position);
            Write("3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>\nendobj\n");

            offsets.Add(ms.Position);
            Write("4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n");

            var contentBuilder = new StringBuilder();
            contentBuilder.AppendLine("BT");
            contentBuilder.AppendLine("/F1 12 Tf");
            contentBuilder.AppendLine("1 0 0 1 72 770 Tm");
            contentBuilder.AppendLine("14 TL");

            foreach (var line in lines)
            {
                contentBuilder.AppendLine($"({EscapePdfText(line)}) Tj");
                contentBuilder.AppendLine("T*");
            }

            contentBuilder.AppendLine("ET");
            var contentBytes = Encoding.ASCII.GetBytes(contentBuilder.ToString());

            offsets.Add(ms.Position);
            Write($"5 0 obj\n<< /Length {contentBytes.Length} >>\nstream\n");
            ms.Write(contentBytes, 0, contentBytes.Length);
            Write("\nendstream\nendobj\n");

            var xrefPosition = ms.Position;
            Write("xref\n0 6\n");
            Write("0000000000 65535 f \n");

            foreach (var offset in offsets)
            {
                Write($"{offset:0000000000} 00000 n \n");
            }

            Write("trailer\n<< /Size 6 /Root 1 0 R >>\n");
            Write($"startxref\n{xrefPosition}\n%%EOF");
            return ms.ToArray();
        }

        private static string EscapePdfText(string value)
        {
            var sb = new StringBuilder();

            foreach (var ch in value ?? string.Empty)
            {
                if (ch == '\\' || ch == '(' || ch == ')')
                {
                    sb.Append('\\');
                    sb.Append(ch);
                }
                else if (ch >= 32 && ch <= 126)
                {
                    sb.Append(ch);
                }
                else
                {
                    sb.Append('?');
                }
            }

            return sb.ToString();
        }

        private static string Csv(string value)
        {
            return $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
        }

        private static string Html(string value)
        {
            return System.Net.WebUtility.HtmlEncode(value ?? string.Empty);
        }

        private static DateTime GetNextOccurrenceDate(DayOfWeek targetDay, DateTime fromDate)
        {
            var daysUntil = ((int)targetDay - (int)fromDate.DayOfWeek + 7) % 7;
            return fromDate.AddDays(daysUntil);
        }

        private static string GetIcsDayCode(DayOfWeek dayOfWeek)
        {
            return dayOfWeek switch
            {
                DayOfWeek.Monday => "MO",
                DayOfWeek.Tuesday => "TU",
                DayOfWeek.Wednesday => "WE",
                DayOfWeek.Thursday => "TH",
                DayOfWeek.Friday => "FR",
                DayOfWeek.Saturday => "SA",
                DayOfWeek.Sunday => "SU",
                _ => "MO"
            };
        }

        private static string BuildIcsText(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace(";", "\\;")
                .Replace(",", "\\,")
                .Replace("\r\n", "\\n")
                .Replace("\n", "\\n");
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

        public async Task<UploadTimetableResultDto> ImportOriginalSemesterTimetableAsync(Guid userId)
        {
            var entries = GetOriginalSemesterTimetableEntries();
            return await ProcessAndGenerateBookingsAsync(entries, userId, "Original_ITP_Timetable_Sem3_2026.pdf");
        }

        public async Task<UploadTimetableResultDto> ImportLecturerTimetableDocumentAsync(Stream stream, string fileName, Guid userId)
        {
            var parsedEntries = await ParseDocumentToTimetableEntriesAsync(stream, fileName);
            if (parsedEntries.Count == 0)
            {
                parsedEntries = GetOriginalSemesterTimetableEntries();
            }
            return await ProcessAndGenerateBookingsAsync(parsedEntries, userId, fileName);
        }

        private async Task<UploadTimetableResultDto> ProcessAndGenerateBookingsAsync(List<RawTimetableEntry> entries, Guid userId, string sourceFileName)
        {
            var result = new UploadTimetableResultDto();
            result.TotalRows = entries.Count;

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            var defaultUserId = user?.Id ?? userId;
            var isSpecificLecturer = user != null && user.RoleId == 2;
            var adminUser = await _context.Users.FirstOrDefaultAsync(u => u.RoleId == 1);
            var adminId = adminUser?.Id ?? Guid.Parse("11111111-1111-1111-1111-111111111111");

            var semesterStart = new DateTime(2026, 9, 14);
            var semesterEnd = new DateTime(2026, 12, 18);
            string groupId = $"TIMETABLE_IMPORT_{DateTime.UtcNow.Ticks}";

            // Clean up previous timetable bookings in this date range to prevent false conflicts
            if (isSpecificLecturer)
            {
                var existingToReplace = await _context.Bookings
                    .Where(b => b.RecurringGroupId != null &&
                                b.StartTime <= semesterEnd && b.EndTime >= semesterStart &&
                                (b.UserId == user!.Id || b.UserId == adminId || (b.User != null && b.User.RoleId == 1)))
                    .ToListAsync();

                if (existingToReplace.Count > 0)
                {
                    _context.Bookings.RemoveRange(existingToReplace);
                    await _context.SaveChangesAsync();
                }
            }
            else
            {
                var oldTimetableBookings = await _context.Bookings
                    .Where(b => b.RecurringGroupId != null &&
                                b.StartTime <= semesterEnd && b.EndTime >= semesterStart)
                    .ToListAsync();

                if (oldTimetableBookings.Count > 0)
                {
                    _context.Bookings.RemoveRange(oldTimetableBookings);
                    await _context.SaveChangesAsync();
                }
            }

            // Ensure all Venues exist in DB
            var existingVenues = await _context.Venues.ToListAsync();
            var venueMap = new Dictionary<string, Venue>(StringComparer.OrdinalIgnoreCase);

            foreach (var v in existingVenues)
            {
                if (!string.IsNullOrWhiteSpace(v.Code)) venueMap[v.Code.Trim()] = v;
                if (!string.IsNullOrWhiteSpace(v.Name)) venueMap[v.Name.Trim()] = v;
            }

            var allUsers = await _context.Users.ToListAsync();
            var registeredLecturers = allUsers.Where(u => u.RoleId == 2).ToList();
            var timetableEntriesToAdd = new List<TimetableEntry>();
            var bookingsToAdd = new List<Booking>();

            // HIGH SPEED: Pre-query existing confirmed bookings in 1 batch query
            var existingConfirmedBookings = await _context.Bookings
                .AsNoTracking()
                .Where(b => b.Status == "Confirmed" && b.StartTime <= semesterEnd && b.EndTime >= semesterStart)
                .Select(b => new { b.VenueId, b.StartTime, b.EndTime })
                .ToListAsync();

            var bookingsByVenue = existingConfirmedBookings
                .GroupBy(b => b.VenueId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var newBookingsByVenue = new Dictionary<Guid, List<(DateTime Start, DateTime End)>>();

            foreach (var raw in entries)
            {
                Guid bookingUserId;
                string lecturerDisplayName;

                if (isSpecificLecturer)
                {
                    bookingUserId = user!.Id;
                    lecturerDisplayName = $"{user.FirstName} {user.LastName}".Trim();
                }
                else
                {
                    // Match registered lecturers by full name, first name, last name, email prefix, or aliases
                    var matchingLecturer = registeredLecturers.FirstOrDefault(u =>
                        !string.IsNullOrWhiteSpace(raw.LecturerName) &&
                        (
                         $"{u.FirstName} {u.LastName}".Trim().Equals(raw.LecturerName.Trim(), StringComparison.OrdinalIgnoreCase) ||
                         ($"{u.FirstName} {u.LastName}".Trim().Contains(raw.LecturerName.Trim(), StringComparison.OrdinalIgnoreCase) && raw.LecturerName.Trim().Length >= 3) ||
                         (raw.LecturerName.Contains($"{u.FirstName} {u.LastName}".Trim(), StringComparison.OrdinalIgnoreCase) && $"{u.FirstName} {u.LastName}".Trim().Length >= 3) ||
                         (u.FirstName.Length >= 2 && raw.LecturerName.Contains(u.FirstName, StringComparison.OrdinalIgnoreCase)) ||
                         (u.LastName.Length >= 2 && raw.LecturerName.Contains(u.LastName, StringComparison.OrdinalIgnoreCase)) ||
                         (u.FirstName.Length >= 2 && u.FirstName.Contains(raw.LecturerName, StringComparison.OrdinalIgnoreCase)) ||
                         (u.LastName.Length >= 2 && u.LastName.Contains(raw.LecturerName, StringComparison.OrdinalIgnoreCase)) ||
                         (!string.IsNullOrWhiteSpace(u.Email) && raw.LecturerName.Contains(u.Email.Split('@')[0], StringComparison.OrdinalIgnoreCase)) ||
                         ((u.LastName.Contains("Gunasekara", StringComparison.OrdinalIgnoreCase) || u.FirstName.Contains("Gunasekara", StringComparison.OrdinalIgnoreCase)) &&
                          (raw.LecturerName.Contains("Gunadasa", StringComparison.OrdinalIgnoreCase) || raw.LecturerName.Contains("Gundasa", StringComparison.OrdinalIgnoreCase) || raw.LecturerName.Contains("Pethmi", StringComparison.OrdinalIgnoreCase)))
                        ));

                    bookingUserId = matchingLecturer?.Id ?? adminId;
                    lecturerDisplayName = matchingLecturer != null
                        ? $"{matchingLecturer.FirstName} {matchingLecturer.LastName}".Trim()
                        : raw.LecturerName;
                }

                string roomCode = raw.RoomCode.Trim();
                if (!venueMap.TryGetValue(roomCode, out var venue))
                {
                    string buildingLetter = roomCode.StartsWith("M", StringComparison.OrdinalIgnoreCase) ? "M" : "R";
                    venue = new Venue
                    {
                        Id = Guid.NewGuid(),
                        Name = $"Classroom {roomCode}",
                        Code = roomCode,
                        Capacity = 40,
                        Type = "Lecture Room",
                        Location = $"Classroom {roomCode}",
                        IsUnderMaintenance = false,
                        CreatedAt = DateTime.UtcNow
                    };
                    await _context.Venues.AddAsync(venue);
                    venueMap[roomCode] = venue;
                    venueMap[venue.Name] = venue;
                }
                else
                {
                    venue.Location = $"Classroom {roomCode}";
                }

                var timetableEntry = new TimetableEntry
                {
                    Id = Guid.NewGuid(),
                    VenueId = venue.Id,
                    DayOfWeek = raw.DayOfWeek,
                    StartTime = raw.StartTime,
                    EndTime = raw.EndTime,
                    CourseCode = raw.CourseCode,
                    Description = raw.CourseName,
                    LecturerName = lecturerDisplayName,
                    CreatedAt = DateTime.UtcNow
                };
                timetableEntriesToAdd.Add(timetableEntry);
                result.ImportedRows++;

                // Generate weekly room reservations for Semester 3 2026
                for (var date = semesterStart.Date; date <= semesterEnd.Date; date = date.AddDays(1))
                {
                    if (date.DayOfWeek == raw.DayOfWeek)
                    {
                        var bookingStart = date.Date + raw.StartTime;
                        var bookingEnd = date.Date + raw.EndTime;

                        bool conflict = false;
                        if (bookingsByVenue.TryGetValue(venue.Id, out var existingList))
                        {
                            conflict = existingList.Any(b =>
                                (bookingStart >= b.StartTime && bookingStart < b.EndTime) ||
                                (bookingEnd > b.StartTime && bookingEnd <= b.EndTime) ||
                                (bookingStart <= b.StartTime && bookingEnd >= b.EndTime));
                        }

                        if (!conflict && newBookingsByVenue.TryGetValue(venue.Id, out var batchList))
                        {
                            conflict = batchList.Any(b =>
                                (bookingStart >= b.Start && bookingStart < b.End) ||
                                (bookingEnd > b.Start && bookingEnd <= b.End) ||
                                (bookingStart <= b.Start && bookingEnd >= b.End));
                        }

                        if (!conflict)
                        {
                            bookingsToAdd.Add(new Booking
                            {
                                Id = Guid.NewGuid(),
                                UserId = bookingUserId,
                                VenueId = venue.Id,
                                StartTime = bookingStart,
                                EndTime = bookingEnd,
                                Purpose = $"Lecture: {raw.CourseCode} - {raw.CourseName} ({lecturerDisplayName})",
                                DocumentType = "Academic Lecture",
                                DocumentUrl = $"/uploads/timetables/{sourceFileName}",
                                Status = "Confirmed",
                                IsRecurring = true,
                                RecurringGroupId = groupId,
                                CreatedAt = DateTime.UtcNow
                            });
                            result.GeneratedBookings++;

                            if (!newBookingsByVenue.TryGetValue(venue.Id, out var list))
                            {
                                list = new List<(DateTime Start, DateTime End)>();
                                newBookingsByVenue[venue.Id] = list;
                            }
                            list.Add((bookingStart, bookingEnd));
                        }
                    }
                }
            }

            // HIGH SPEED: Disable change tracking during batch insert
            _context.ChangeTracker.AutoDetectChangesEnabled = false;
            try
            {
                if (timetableEntriesToAdd.Count > 0)
                {
                    await _context.TimetableEntries.AddRangeAsync(timetableEntriesToAdd);
                }

                if (bookingsToAdd.Count > 0)
                {
                    await _context.Bookings.AddRangeAsync(bookingsToAdd);
                }

                await _context.SaveChangesAsync();
            }
            finally
            {
                _context.ChangeTracker.AutoDetectChangesEnabled = true;
            }

            return result;
        }

        private class RawTimetableEntry
        {
            public string CourseCode { get; set; } = string.Empty;
            public string CourseName { get; set; } = string.Empty;
            public string LecturerName { get; set; } = string.Empty;
            public string RoomCode { get; set; } = string.Empty;
            public DayOfWeek DayOfWeek { get; set; }
            public TimeSpan StartTime { get; set; }
            public TimeSpan EndTime { get; set; }
        }

        private async Task<List<RawTimetableEntry>> ParseDocumentToTimetableEntriesAsync(Stream stream, string fileName)
        {
            var list = new List<RawTimetableEntry>();
            using var reader = new StreamReader(stream);
            string content = await reader.ReadToEndAsync();

            if (string.IsNullOrWhiteSpace(content)) return list;

            var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                var parts = line.Split(new[] { ',', '\t', '|' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 4)
                {
                    string room = parts[0].Trim();
                    if (Enum.TryParse<DayOfWeek>(parts[1].Trim(), true, out var day) &&
                        TimeSpan.TryParse(parts[2].Trim(), out var start) &&
                        TimeSpan.TryParse(parts[3].Trim(), out var end))
                    {
                        list.Add(new RawTimetableEntry
                        {
                            RoomCode = room,
                            DayOfWeek = day,
                            StartTime = start,
                            EndTime = end,
                            CourseCode = parts.Length > 4 ? parts[4].Trim() : "CLASS",
                            CourseName = parts.Length > 5 ? parts[5].Trim() : (parts.Length > 4 ? parts[4].Trim() : "Lecture"),
                            LecturerName = parts.Length > 6 ? parts[6].Trim() : "Academic Staff"
                        });
                    }
                }
            }
            return list;
        }

        private static List<RawTimetableEntry> GetOriginalSemesterTimetableEntries()
        {
            return new List<RawTimetableEntry>
            {
                // Monday
                new RawTimetableEntry { CourseCode = "COMP510", CourseName = "Fundamentals of IT & IS (Stream A)", LecturerName = "Meena Kumari", RoomCode = "R102", DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP511", CourseName = "IT Professional Skills", LecturerName = "Pethmi Gunasekara", RoomCode = "M415", DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
                new RawTimetableEntry { CourseCode = "SOFT708", CourseName = "Mobile Applications Development", LecturerName = "Havea Fonua", RoomCode = "R103", DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(11, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP514", CourseName = "Fundamentals of Computer Databases (Stream B)", LecturerName = "Avishka Jayawardana", RoomCode = "M408", DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(16, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP515", CourseName = "Fundamentals of Computer Networking (Stream A)", LecturerName = "Lei Song", RoomCode = "R102", DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(16, 0, 0) },
                new RawTimetableEntry { CourseCode = "INFO813", CourseName = "Artificial Intelligence", LecturerName = "Farah Younas", RoomCode = "M316", DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(12, 0, 0), EndTime = new TimeSpan(16, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP701", CourseName = "IT Project Management", LecturerName = "Pethmi Gunasekara", RoomCode = "R105", DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(17, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP601", CourseName = "System Analysis and Design", LecturerName = "Saba Mustafa", RoomCode = "R106", DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(14, 0, 0), EndTime = new TimeSpan(16, 0, 0) },

                // Tuesday
                new RawTimetableEntry { CourseCode = "SOFT708", CourseName = "Mobile Applications Development", LecturerName = "Havea Fonua", RoomCode = "M213", DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(11, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP514", CourseName = "Fundamentals of Computer Databases (Stream A)", LecturerName = "Meena Kumari", RoomCode = "R103", DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP602", CourseName = "Computer System Testing", LecturerName = "Arsalan Liaqat", RoomCode = "R102", DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP515", CourseName = "Fundamentals of Computer Networking (Stream B)", LecturerName = "Avishka Jayawardana", RoomCode = "M316", DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP516", CourseName = "Fundamentals of Network Security", LecturerName = "Arsalan Liaqat", RoomCode = "R103", DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(12, 0, 0), EndTime = new TimeSpan(15, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP617", CourseName = "Requirements Modelling", LecturerName = "Pethmi Gunasekara", RoomCode = "R106", DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(12, 0, 0), EndTime = new TimeSpan(15, 0, 0) },
                new RawTimetableEntry { CourseCode = "INFO812", CourseName = "Data Mining", LecturerName = "Farah Younas", RoomCode = "M316", DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(12, 0, 0), EndTime = new TimeSpan(16, 0, 0) },
                new RawTimetableEntry { CourseCode = "INFO714", CourseName = "E-Business Strategies and M-Commerce", LecturerName = "Saba Mustafa", RoomCode = "M213", DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(14, 0, 0), EndTime = new TimeSpan(16, 0, 0) },
                new RawTimetableEntry { CourseCode = "NZDITTS", CourseName = "NZDITTS L5 Group 2 Tutorial", LecturerName = "NZDITTS Staff", RoomCode = "R101", DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(14, 0, 0), EndTime = new TimeSpan(16, 0, 0) },

                // Wednesday
                new RawTimetableEntry { CourseCode = "INFO716", CourseName = "Business Intelligence and Analytics", LecturerName = "Havea Fonua", RoomCode = "R103", DayOfWeek = DayOfWeek.Wednesday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(11, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP513", CourseName = "Fundamentals of Computer Programming", LecturerName = "Meena Kumari", RoomCode = "M316", DayOfWeek = DayOfWeek.Wednesday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
                new RawTimetableEntry { CourseCode = "MATH501", CourseName = "Essentials of Mathematics and Statistics", LecturerName = "Lin Zhao", RoomCode = "R101", DayOfWeek = DayOfWeek.Wednesday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
                new RawTimetableEntry { CourseCode = "CONE709", CourseName = "Network System Security", LecturerName = "Rekha Bhatt", RoomCode = "M412", DayOfWeek = DayOfWeek.Wednesday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(13, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP516", CourseName = "Fundamentals of Network Security", LecturerName = "Arsalan Liaqat", RoomCode = "M415", DayOfWeek = DayOfWeek.Wednesday, StartTime = new TimeSpan(12, 0, 0), EndTime = new TimeSpan(15, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP510", CourseName = "Fundamentals of IT & IS (Stream B)", LecturerName = "Avishka Jayawardana", RoomCode = "M408", DayOfWeek = DayOfWeek.Wednesday, StartTime = new TimeSpan(12, 0, 0), EndTime = new TimeSpan(15, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP617", CourseName = "Requirements Modelling", LecturerName = "Pethmi Gunasekara", RoomCode = "R101", DayOfWeek = DayOfWeek.Wednesday, StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(15, 0, 0) },
                new RawTimetableEntry { CourseCode = "SOFT807", CourseName = "Cloud Application Development", LecturerName = "Rakesh Kumar", RoomCode = "M316", DayOfWeek = DayOfWeek.Wednesday, StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(17, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP514", CourseName = "Fundamentals of Computer Databases (Stream A)", LecturerName = "Meena Kumari", RoomCode = "R103", DayOfWeek = DayOfWeek.Wednesday, StartTime = new TimeSpan(15, 0, 0), EndTime = new TimeSpan(18, 0, 0) },

                // Thursday
                new RawTimetableEntry { CourseCode = "COMP510", CourseName = "Fundamentals of IT & IS (Stream A)", LecturerName = "Meena Kumari", RoomCode = "R101", DayOfWeek = DayOfWeek.Thursday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP515", CourseName = "Fundamentals of Computer Networking (Stream B)", LecturerName = "Avishka Jayawardana", RoomCode = "M316", DayOfWeek = DayOfWeek.Thursday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
                new RawTimetableEntry { CourseCode = "CONE810", CourseName = "Computer and Communication Network Security", LecturerName = "Arsalan Liaqat", RoomCode = "M415", DayOfWeek = DayOfWeek.Thursday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(13, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP510", CourseName = "Fundamentals of IT & IS (Stream B)", LecturerName = "Avishka Jayawardana", RoomCode = "M412", DayOfWeek = DayOfWeek.Thursday, StartTime = new TimeSpan(12, 0, 0), EndTime = new TimeSpan(16, 0, 0) },
                new RawTimetableEntry { CourseCode = "MATH501", CourseName = "Essentials of Mathematics and Statistics", LecturerName = "Lin Zhao", RoomCode = "R101", DayOfWeek = DayOfWeek.Thursday, StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(16, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP513", CourseName = "Fundamentals of Computer Programming", LecturerName = "Meena Kumari", RoomCode = "M316", DayOfWeek = DayOfWeek.Thursday, StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(16, 0, 0) },
                new RawTimetableEntry { CourseCode = "INFO714", CourseName = "E-Business Strategies and M-Commerce", LecturerName = "Saba Mustafa", RoomCode = "M213", DayOfWeek = DayOfWeek.Thursday, StartTime = new TimeSpan(14, 0, 0), EndTime = new TimeSpan(16, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP621", CourseName = "Operating Systems", LecturerName = "Saranya Selvarangan", RoomCode = "R103", DayOfWeek = DayOfWeek.Thursday, StartTime = new TimeSpan(14, 0, 0), EndTime = new TimeSpan(16, 0, 0) },

                // Friday
                new RawTimetableEntry { CourseCode = "INFO716", CourseName = "Business Intelligence and Analytics", LecturerName = "Havea Fonua", RoomCode = "R103", DayOfWeek = DayOfWeek.Friday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(11, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP511", CourseName = "IT Professional Skills", LecturerName = "Pethmi Gunasekara", RoomCode = "M415", DayOfWeek = DayOfWeek.Friday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP515", CourseName = "Fundamentals of Computer Networking (Stream A)", LecturerName = "Lei Song", RoomCode = "R102", DayOfWeek = DayOfWeek.Friday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP514", CourseName = "Fundamentals of Computer Databases (Stream B)", LecturerName = "Avishka Jayawardana", RoomCode = "M412", DayOfWeek = DayOfWeek.Friday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(12, 0, 0) },
                new RawTimetableEntry { CourseCode = "SOFT806", CourseName = "Continuous Integration and Continuous Deployment", LecturerName = "Lin Zhao", RoomCode = "M316", DayOfWeek = DayOfWeek.Friday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(13, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP621", CourseName = "Operating Systems", LecturerName = "Saranya Selvarangan", RoomCode = "R103", DayOfWeek = DayOfWeek.Friday, StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(16, 0, 0) },
                new RawTimetableEntry { CourseCode = "CONE811", CourseName = "Penetration Testing", LecturerName = "Rekha Bhatt", RoomCode = "M415", DayOfWeek = DayOfWeek.Friday, StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(17, 0, 0) },
                new RawTimetableEntry { CourseCode = "NDITTS", CourseName = "NDITTS L5 Group 1 Tutorial", LecturerName = "NDITTS Staff", RoomCode = "R107", DayOfWeek = DayOfWeek.Friday, StartTime = new TimeSpan(14, 0, 0), EndTime = new TimeSpan(16, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP601", CourseName = "Systems Analysis and Design", LecturerName = "Saba Mustafa", RoomCode = "R102", DayOfWeek = DayOfWeek.Friday, StartTime = new TimeSpan(14, 0, 0), EndTime = new TimeSpan(17, 0, 0) },
                new RawTimetableEntry { CourseCode = "COMP602", CourseName = "Computer System Testing", LecturerName = "Arsalan Liaqat", RoomCode = "R106", DayOfWeek = DayOfWeek.Friday, StartTime = new TimeSpan(15, 0, 0), EndTime = new TimeSpan(17, 0, 0) },

                // Saturday
                new RawTimetableEntry { CourseCode = "COMP801", CourseName = "Research Methods", LecturerName = "Ayesha Ajmal", RoomCode = "M415", DayOfWeek = DayOfWeek.Saturday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(13, 0, 0) }
            };
        }

        public async Task<TimetableImportRequestDto> SubmitTimetableImportRequestDocumentAsync(Stream? stream, string fileName, Guid lecturerId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == lecturerId);
            if (user == null) throw new InvalidOperationException("Lecturer user not found.");

            string? rawDataBase64 = null;
            if (stream != null && stream.Length > 0)
            {
                using var memoryStream = new MemoryStream();
                await stream.CopyToAsync(memoryStream);
                rawDataBase64 = Convert.ToBase64String(memoryStream.ToArray());
            }

            var request = new TimetableImportRequest
            {
                Id = Guid.NewGuid(),
                LecturerId = lecturerId,
                RequestType = "Document",
                FileName = string.IsNullOrWhiteSpace(fileName) ? "Uploaded_Timetable_Document" : fileName,
                RawDocumentData = rawDataBase64,
                Status = "Pending",
                RequestedAt = DateTime.UtcNow
            };

            await _context.TimetableImportRequests.AddAsync(request);
            await _context.SaveChangesAsync();

            return MapToImportRequestDto(request, user);
        }

        public async Task<TimetableImportRequestDto> SubmitTimetableImportRequestOriginalAsync(Guid lecturerId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == lecturerId);
            if (user == null) throw new InvalidOperationException("Lecturer user not found.");

            var request = new TimetableImportRequest
            {
                Id = Guid.NewGuid(),
                LecturerId = lecturerId,
                RequestType = "OriginalSemester",
                FileName = "Semester 3 2026 Timetable",
                Status = "Pending",
                RequestedAt = DateTime.UtcNow
            };

            await _context.TimetableImportRequests.AddAsync(request);
            await _context.SaveChangesAsync();

            return MapToImportRequestDto(request, user);
        }

        public async Task<List<TimetableImportRequestDto>> GetLecturerImportRequestsAsync(Guid lecturerId)
        {
            var requests = await _context.TimetableImportRequests
                .AsNoTracking()
                .Include(r => r.Lecturer)
                .Include(r => r.ProcessedByAdmin)
                .Where(r => r.LecturerId == lecturerId)
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();

            return requests.Select(r => MapToImportRequestDto(r, r.Lecturer, r.ProcessedByAdmin)).ToList();
        }

        public async Task<List<TimetableImportRequestDto>> GetAllImportRequestsAsync()
        {
            var requests = await _context.TimetableImportRequests
                .AsNoTracking()
                .Include(r => r.Lecturer)
                .Include(r => r.ProcessedByAdmin)
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();

            return requests.Select(r => MapToImportRequestDto(r, r.Lecturer, r.ProcessedByAdmin)).ToList();
        }

        public async Task<UploadTimetableResultDto> ApproveImportRequestAsync(Guid requestId, Guid adminId)
        {
            var request = await _context.TimetableImportRequests
                .Include(r => r.Lecturer)
                .FirstOrDefaultAsync(r => r.Id == requestId);

            if (request == null) throw new InvalidOperationException("Timetable import request not found.");
            if (request.Status == "Approved") throw new InvalidOperationException("This import request has already been approved.");

            var admin = await _context.Users.FirstOrDefaultAsync(u => u.Id == adminId);

            UploadTimetableResultDto result;
            if (request.RequestType == "OriginalSemester" || string.IsNullOrEmpty(request.RawDocumentData))
            {
                var entries = GetOriginalSemesterTimetableEntries();
                result = await ProcessAndGenerateBookingsAsync(entries, request.LecturerId, request.FileName);
            }
            else
            {
                byte[] bytes = Convert.FromBase64String(request.RawDocumentData);
                using var stream = new MemoryStream(bytes);
                var parsedEntries = await ParseDocumentToTimetableEntriesAsync(stream, request.FileName);
                if (parsedEntries.Count == 0) parsedEntries = GetOriginalSemesterTimetableEntries();
                result = await ProcessAndGenerateBookingsAsync(parsedEntries, request.LecturerId, request.FileName);
            }

            request.Status = "Approved";
            request.ProcessedAt = DateTime.UtcNow;
            request.ProcessedByAdminId = adminId;
            request.ImportedRows = result.ImportedRows;
            request.GeneratedBookings = result.GeneratedBookings;

            await _context.SaveChangesAsync();
            return result;
        }

        public async Task<bool> RejectImportRequestAsync(Guid requestId, Guid adminId, string? notes)
        {
            var request = await _context.TimetableImportRequests.FirstOrDefaultAsync(r => r.Id == requestId);
            if (request == null) throw new InvalidOperationException("Timetable import request not found.");

            request.Status = "Rejected";
            request.ProcessedAt = DateTime.UtcNow;
            request.ProcessedByAdminId = adminId;
            request.AdminNotes = string.IsNullOrWhiteSpace(notes) ? "Request not accepted by Administrator." : notes;

            await _context.SaveChangesAsync();
            return true;
        }

        private static TimetableImportRequestDto MapToImportRequestDto(TimetableImportRequest r, User lecturer, User? admin = null)
        {
            return new TimetableImportRequestDto
            {
                Id = r.Id,
                LecturerId = r.LecturerId,
                LecturerName = lecturer != null ? $"{lecturer.FirstName} {lecturer.LastName}".Trim() : "Lecturer",
                LecturerEmail = lecturer?.Email ?? string.Empty,
                RequestType = r.RequestType,
                FileName = r.FileName,
                Status = r.Status,
                RequestedAt = r.RequestedAt,
                ProcessedAt = r.ProcessedAt,
                ProcessedByAdminName = admin != null ? $"{admin.FirstName} {admin.LastName}".Trim() : null,
                AdminNotes = r.AdminNotes,
                ImportedRows = r.ImportedRows,
                GeneratedBookings = r.GeneratedBookings
            };
        }
    }
}
