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
        Task<List<BookingDto>> GetUserBookingsAsync(Guid userId);
        Task<List<BookingDto>> GetAllBookingsAsync();
        Task<bool> CancelBookingAsync(Guid userId, Guid bookingId, bool isAdmin = false);
        Task<BookingStatisticsDto> GetStatisticsAsync();
    }
}
