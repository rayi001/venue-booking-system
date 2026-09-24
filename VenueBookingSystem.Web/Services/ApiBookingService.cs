using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;

namespace VenueBookingSystem.Web.Services
{
    public class ApiBookingService : IBookingService
    {
        private readonly HttpClient _httpClient;

        public ApiBookingService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<CheckAvailabilityResponse> CheckAvailabilityAsync(CheckAvailabilityRequest request)
        {
            var response = await _httpClient.PostAsJsonAsync("api/Booking/check-availability", request);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<CheckAvailabilityResponse>();
                return result ?? new CheckAvailabilityResponse { IsAvailable = false, Reason = "Invalid response format" };
            }
            return new CheckAvailabilityResponse { IsAvailable = false, Reason = "API error" };
        }

        public async Task<BookingDto> CreateBookingAsync(Guid userId, CreateBookingRequest request)
        {
            var response = await _httpClient.PostAsJsonAsync("api/Booking", request);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<BookingDto>())!;
        }

        public async Task<BookingDto> UpdateBookingAsync(Guid userId, Guid bookingId, UpdateBookingRequest request, bool isAdmin = false)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/Booking/{bookingId}", request);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<BookingDto>())!;
        }

        public async Task<List<BookingDto>> GetUserBookingsAsync(Guid userId)
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<BookingDto>>($"api/Booking/my-bookings?userId={userId}");
                return result ?? new List<BookingDto>();
            }
            catch
            {
                return new List<BookingDto>();
            }
        }

        public async Task<List<BookingDto>> GetAllBookingsAsync()
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<BookingDto>>("api/Booking/all?pageSize=500");
                return result ?? new List<BookingDto>();
            }
            catch
            {
                return new List<BookingDto>();
            }
        }

        public async Task<List<BookingDto>> GetPendingBookingsAsync()
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<BookingDto>>("api/Booking/pending");
                return result ?? new List<BookingDto>();
            }
            catch
            {
                return new List<BookingDto>();
            }
        }

        public async Task<BookingDto?> GetBookingByIdAsync(Guid bookingId)
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<BookingDto>($"api/Booking/{bookingId}");
            }
            catch
            {
                return null;
            }
        }

        public async Task<bool> CancelBookingAsync(Guid userId, Guid bookingId, bool isAdmin = false)
        {
            var response = await _httpClient.PostAsync($"api/Booking/{bookingId}/cancel", null);
            return response.IsSuccessStatusCode;
        }

        public async Task<BookingDto> ApproveBookingAsync(Guid bookingId, Guid approvedBy, ApproveBookingRequest? request = null)
        {
            var response = await _httpClient.PostAsJsonAsync($"api/Booking/{bookingId}/approve", request ?? new ApproveBookingRequest());
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<BookingDto>())!;
        }

        public async Task<BookingDto> RejectBookingAsync(Guid bookingId, Guid rejectedBy, RejectBookingRequest request)
        {
            var response = await _httpClient.PostAsJsonAsync($"api/Booking/{bookingId}/reject", request);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<BookingDto>())!;
        }

        public async Task<BookingDto> ReallocateBookingAsync(Guid bookingId, Guid newVenueId, string? adminComment, Guid adminUserId)
        {
            var response = await _httpClient.PostAsJsonAsync($"api/Booking/{bookingId}/reallocate", new { newVenueId, adminComment });
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<BookingDto>())!;
        }

        public async Task<bool> CancelBookingWithCommentAsync(Guid bookingId, string adminComment, Guid adminUserId)
        {
            var response = await _httpClient.PostAsJsonAsync($"api/Booking/{bookingId}/cancel", new { reason = adminComment });
            return response.IsSuccessStatusCode;
        }

        public async Task<RecurringBookingResultDto> CreateRecurringBookingAsync(Guid userId, CreateRecurringBookingRequest request)
        {
            var response = await _httpClient.PostAsJsonAsync("api/Booking/recurring", request);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<RecurringBookingResultDto>())!;
        }

        public async Task<BookingStatisticsDto> GetStatisticsAsync()
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<BookingStatisticsDto>("api/Booking/stats");
                return result ?? new BookingStatisticsDto();
            }
            catch
            {
                return new BookingStatisticsDto();
            }
        }

        public async Task<UtilizationReportDto> GetUtilizationReportAsync()
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<UtilizationReportDto>("api/Booking/utilization-report");
                return result ?? new UtilizationReportDto();
            }
            catch
            {
                return new UtilizationReportDto();
            }
        }

        public async Task<int> SendUpcomingBookingRemindersAsync()
        {
            try
            {
                var response = await _httpClient.PostAsync("api/Booking/send-reminders", null);
                if (response.IsSuccessStatusCode)
                {
                    var count = await response.Content.ReadFromJsonAsync<int>();
                    return count;
                }
            }
            catch { }
            return 0;
        }

        public async Task<bool> SendBookingReminderAsync(Guid bookingId)
        {
            var response = await _httpClient.PostAsync($"api/Booking/{bookingId}/send-reminder", null);
            return response.IsSuccessStatusCode;
        }
    }
}
