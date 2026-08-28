using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Common.Models;

namespace VenueBookingSystem.Application.Interfaces
{
    public interface IBookingService
    {
        Task<CheckAvailabilityResponse> CheckAvailabilityAsync(CheckAvailabilityRequest request);
        Task<BookingDto> CreateBookingAsync(Guid userId, CreateBookingRequest request);
        Task<BookingDto> UpdateBookingAsync(Guid userId, Guid bookingId, UpdateBookingRequest request, bool isAdmin = false);
        Task<List<BookingDto>> GetUserBookingsAsync(Guid userId);
        Task<List<BookingDto>> GetAllBookingsAsync();
        Task<List<BookingDto>> GetPendingBookingsAsync();
        Task<BookingDto?> GetBookingByIdAsync(Guid bookingId);
        Task<bool> CancelBookingAsync(Guid userId, Guid bookingId, bool isAdmin = false);
        Task<BookingDto> ApproveBookingAsync(Guid bookingId, Guid approvedBy, ApproveBookingRequest? request = null);
        Task<BookingDto> RejectBookingAsync(Guid bookingId, Guid rejectedBy, RejectBookingRequest request);
        Task<BookingDto> ReallocateBookingAsync(Guid bookingId, Guid newVenueId, string? adminComment, Guid adminUserId);
        Task<bool> CancelBookingWithCommentAsync(Guid bookingId, string adminComment, Guid adminUserId);
        Task<RecurringBookingResultDto> CreateRecurringBookingAsync(Guid userId, CreateRecurringBookingRequest request);
        Task<BookingStatisticsDto> GetStatisticsAsync();
        Task<UtilizationReportDto> GetUtilizationReportAsync();
        Task<int> SendUpcomingBookingRemindersAsync();
        Task<bool> SendBookingReminderAsync(Guid bookingId);
    }
}
