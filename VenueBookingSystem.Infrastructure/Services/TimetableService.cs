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
    }
}
