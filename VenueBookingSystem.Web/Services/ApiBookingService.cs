using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;

namespace VenueBookingSystem.Web.Services
{
    public class ApiBookingService : IBookingService
    {
        private readonly HttpClient _httpClient;
        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        public ApiBookingService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<CheckAvailabilityResponse> CheckAvailabilityAsync(CheckAvailabilityRequest request)
        {
            var response = await _httpClient.PostAsJsonAsync("Booking/check-availability", request);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<CheckAvailabilityResponse>(_jsonOptions)) ?? new CheckAvailabilityResponse();
        }

        public async Task<BookingDto> CreateBookingAsync(Guid userId, CreateBookingRequest request)
        {
            var response = await _httpClient.PostAsJsonAsync("Booking", request);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<BookingDto>(_jsonOptions)) ?? throw new InvalidOperationException("Failed to create booking.");
        }

        public async Task<BookingDto> UpdateBookingAsync(Guid userId, Guid bookingId, UpdateBookingRequest request, bool isAdmin = false)
        {
            var response = await _httpClient.PutAsJsonAsync($"Booking/{bookingId}", request);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<BookingDto>(_jsonOptions)) ?? throw new InvalidOperationException("Failed to update booking.");
        }

        public async Task<List<BookingDto>> GetUserBookingsAsync(Guid userId)
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<BookingDto>>("Booking/my-bookings", _jsonOptions);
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
                var result = await _httpClient.GetFromJsonAsync<List<BookingDto>>("Booking/all", _jsonOptions);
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
                var result = await _httpClient.GetFromJsonAsync<List<BookingDto>>("Booking/pending", _jsonOptions);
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
                return await _httpClient.GetFromJsonAsync<BookingDto>($"Booking/{bookingId}", _jsonOptions);
            }
            catch
            {
                return null;
            }
        }

        public async Task<bool> CancelBookingAsync(Guid userId, Guid bookingId, bool isAdmin = false)
        {
            var response = await _httpClient.PostAsync($"Booking/{bookingId}/cancel", null);
            return response.IsSuccessStatusCode;
        }

        public async Task<BookingDto> ApproveBookingAsync(Guid bookingId, Guid approvedBy, ApproveBookingRequest? request = null)
        {
            var response = await _httpClient.PostAsJsonAsync($"Booking/{bookingId}/approve", request ?? new ApproveBookingRequest());
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<BookingDto>(_jsonOptions)) ?? throw new InvalidOperationException("Failed to approve booking.");
        }

        public async Task<BookingDto> RejectBookingAsync(Guid bookingId, Guid rejectedBy, RejectBookingRequest request)
        {
            var response = await _httpClient.PostAsJsonAsync($"Booking/{bookingId}/reject", request);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<BookingDto>(_jsonOptions)) ?? throw new InvalidOperationException("Failed to reject booking.");
        }

        public async Task<BookingDto> ReallocateBookingAsync(Guid bookingId, Guid newVenueId, string? adminComment, Guid adminUserId)
        {
            var response = await _httpClient.PostAsJsonAsync($"Booking/{bookingId}/reallocate", new { NewVenueId = newVenueId, Comment = adminComment });
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<BookingDto>(_jsonOptions)) ?? throw new InvalidOperationException("Failed to reallocate booking.");
        }

        public async Task<bool> CancelBookingWithCommentAsync(Guid bookingId, string adminComment, Guid adminUserId)
        {
            var response = await _httpClient.PostAsJsonAsync($"Booking/{bookingId}/cancel-with-comment", new { Comment = adminComment });
            return response.IsSuccessStatusCode;
        }

        public async Task<RecurringBookingResultDto> CreateRecurringBookingAsync(Guid userId, CreateRecurringBookingRequest request)
        {
            var response = await _httpClient.PostAsJsonAsync("Booking/recurring", request);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<RecurringBookingResultDto>(_jsonOptions)) ?? new RecurringBookingResultDto();
        }

        public async Task<BookingStatisticsDto> GetStatisticsAsync()
        {
            try
            {
                var stats = await _httpClient.GetFromJsonAsync<BookingStatisticsDto>("Booking/statistics", _jsonOptions);
                return stats ?? new BookingStatisticsDto();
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
                var report = await _httpClient.GetFromJsonAsync<UtilizationReportDto>("Booking/utilization-report", _jsonOptions);
                return report ?? new UtilizationReportDto();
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
                var response = await _httpClient.PostAsync("Booking/trigger-reminders", null);
                if (!response.IsSuccessStatusCode) return 0;
                var res = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions);
                return res.TryGetProperty("count", out var c) ? c.GetInt32() : 0;
            }
            catch
            {
                return 0;
            }
        }

        public async Task<bool> SendBookingReminderAsync(Guid bookingId)
        {
            try
            {
                var response = await _httpClient.PostAsync($"Booking/{bookingId}/send-reminder", null);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
}
