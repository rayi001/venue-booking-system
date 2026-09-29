using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Common.Models;

namespace VenueBookingSystem.Application.Interfaces
{
    public interface ITimetableService
    {
        Task<UploadTimetableResultDto> UploadTimetableCsvAsync(Stream stream);
        Task<UploadTimetableResultDto> ImportLecturerTimetableDocumentAsync(Stream stream, string fileName, Guid userId);
        Task<UploadTimetableResultDto> ImportOriginalSemesterTimetableAsync(Guid userId);
        Task<List<TimetableEntryDto>> GetTimetableForVenueAsync(Guid venueId);
        Task<List<TimetableEntryDto>> GetAllTimetableEntriesAsync();
        Task<TimetableExportResultDto> ExportTimetableAsync(string format, Guid? venueId = null);
    }
}
