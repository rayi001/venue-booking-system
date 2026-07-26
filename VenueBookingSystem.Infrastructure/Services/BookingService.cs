using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Domain.Entities;
using VenueBookingSystem.Infrastructure.Data;

namespace VenueBookingSystem.Infrastructure.Services
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext _context;

        public BookingService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<CheckAvailabilityResponse> CheckAvailabilityAsync(CheckAvailabilityRequest request)
        {
            if (request.StartTime >= request.EndTime)
            {
                return new CheckAvailabilityResponse
                {
                    IsAvailable = false,
                    Reason = "End time must be later than start time.",
                    ConflictType = "Time"
                };
            }

            var venue = await _context.Venues
                .Include(v => v.VenueFeatures)
                .FirstOrDefaultAsync(v => v.Id == request.VenueId);

            if (venue == null)
            {
                return new CheckAvailabilityResponse
                {
                    IsAvailable = false,
                    Reason = "Room does not exist.",
                    ConflictType = "Venue"
                };
            }

            if (venue.IsUnderMaintenance)
            {
                return new CheckAvailabilityResponse
                {
                    IsAvailable = false,
                    Reason = $"Room '{venue.Name}' is currently under maintenance.",
                    ConflictType = "Maintenance"
                };
            }

            // Check required features
            if (request.RequiredFeatureIds != null && request.RequiredFeatureIds.Count > 0)
            {
                var venueFeatureIds = venue.VenueFeatures.Select(vf => vf.FeatureId).ToHashSet();
                var missing = request.RequiredFeatureIds.Where(fid => !venueFeatureIds.Contains(fid)).ToList();
                if (missing.Count > 0)
                {
                    return new CheckAvailabilityResponse
                    {
                        IsAvailable = false,
                        Reason = "Room does not meet all required equipment/feature criteria.",
                        ConflictType = "Features"
                    };
                }
            }

            // Check Timetable clashes
            var dayOfWeek = request.StartTime.DayOfWeek;
            var reqStart = request.StartTime.TimeOfDay;
            var reqEnd = request.EndTime.TimeOfDay;

            var timetableConflict = await _context.TimetableEntries
                .FirstOrDefaultAsync(t => t.VenueId == request.VenueId
                    && t.DayOfWeek == dayOfWeek
                    && t.StartTime < reqEnd
                    && t.EndTime > reqStart);

            if (timetableConflict != null)
            {
                return new CheckAvailabilityResponse
                {
                    IsAvailable = false,
                    Reason = $"Conflict with imported class timetable: {timetableConflict.CourseCode} ({timetableConflict.LecturerName}) scheduled {timetableConflict.StartTime:hh\\:mm}-{timetableConflict.EndTime:hh\\:mm}.",
                    ConflictType = "Timetable"
                };
            }

            // Check existing confirmed bookings
            var bookingConflict = await _context.Bookings
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.VenueId == request.VenueId
                    && b.Status == "Confirmed"
                    && b.StartTime < request.EndTime
                    && b.EndTime > request.StartTime);

            if (bookingConflict != null)
            {
                return new CheckAvailabilityResponse
                {
                    IsAvailable = false,
                    Reason = $"Room is already booked by {bookingConflict.User.FirstName} {bookingConflict.User.LastName} from {bookingConflict.StartTime:g} to {bookingConflict.EndTime:g}.",
                    ConflictType = "Booking"
                };
            }

            return new CheckAvailabilityResponse
            {
                IsAvailable = true,
                Reason = "Room is available for booking."
            };
        }

        public async Task<BookingDto> CreateBookingAsync(Guid userId, CreateBookingRequest request)
        {
            var check = await CheckAvailabilityAsync(new CheckAvailabilityRequest
            {
                VenueId = request.VenueId,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                RequiredFeatureIds = request.RequiredFeatureIds
            });

            if (!check.IsAvailable)
            {
                throw new InvalidOperationException(check.Reason);
            }

            var venue = await _context.Venues.FindAsync(request.VenueId);
            if (venue == null) throw new Exception("Venue not found.");

            string featureNames = string.Empty;
            if (request.RequiredFeatureIds != null && request.RequiredFeatureIds.Count > 0)
            {
                var names = await _context.Features
                    .Where(f => request.RequiredFeatureIds.Contains(f.Id))
                    .Select(f => f.Name)
                    .ToListAsync();
                featureNames = string.Join(", ", names);
            }

            var booking = new Booking
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                VenueId = request.VenueId,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                Purpose = request.Purpose.Trim(),
                DocumentType = string.IsNullOrWhiteSpace(request.DocumentType) ? "Academic Lecture" : request.DocumentType.Trim(),
                DocumentUrl = request.DocumentUrl,
                Status = "Confirmed",
                RequiredFeatures = featureNames,
                CreatedAt = DateTime.UtcNow
            };

            await _context.Bookings.AddAsync(booking);
            await _context.SaveChangesAsync();

            return (await GetBookingByIdAsync(booking.Id))!;
        }

        public async Task<List<BookingDto>> GetUserBookingsAsync(Guid userId)
        {
            var bookings = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Venue)
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.StartTime)
                .ToListAsync();

            return bookings.Select(MapToBookingDto).ToList();
        }

        public async Task<List<BookingDto>> GetAllBookingsAsync()
        {
            var bookings = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Venue)
                .OrderByDescending(b => b.StartTime)
                .ToListAsync();

            return bookings.Select(MapToBookingDto).ToList();
        }

        public async Task<bool> CancelBookingAsync(Guid userId, Guid bookingId, bool isAdmin = false)
        {
            var booking = await _context.Bookings.FindAsync(bookingId);
            if (booking == null) return false;

            if (!isAdmin && booking.UserId != userId)
            {
                throw new UnauthorizedAccessException("You are not authorized to cancel this booking.");
            }

            booking.Status = "Cancelled";
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<BookingStatisticsDto> GetStatisticsAsync()
        {
            var totalBookings = await _context.Bookings.CountAsync();
            var confirmedBookings = await _context.Bookings.CountAsync(b => b.Status == "Confirmed");
            var cancelledBookings = await _context.Bookings.CountAsync(b => b.Status == "Cancelled");
            var activeVenues = await _context.Venues.CountAsync(v => !v.IsUnderMaintenance);

            var topVenues = await _context.Bookings
                .Include(b => b.Venue)
                .Where(b => b.Status == "Confirmed")
                .GroupBy(b => b.Venue.Name)
                .Select(g => new TopBookedVenueDto
                {
                    VenueName = g.Key,
                    BookingCount = g.Count()
                })
                .OrderByDescending(t => t.BookingCount)
                .Take(5)
                .ToListAsync();

            return new BookingStatisticsDto
            {
                TotalBookings = totalBookings,
                ConfirmedBookings = confirmedBookings,
                CancelledBookings = cancelledBookings,
                ActiveVenues = activeVenues,
                TopVenues = topVenues
            };
        }

        private async Task<BookingDto?> GetBookingByIdAsync(Guid id)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == id);

            return booking == null ? null : MapToBookingDto(booking);
        }

        private static BookingDto MapToBookingDto(Booking b)
        {
            return new BookingDto
            {
                Id = b.Id,
                UserId = b.UserId,
                UserEmail = b.User?.Email ?? string.Empty,
                UserName = b.User != null ? $"{b.User.FirstName} {b.User.LastName}".Trim() : string.Empty,
                VenueId = b.VenueId,
                VenueName = b.Venue?.Name ?? string.Empty,
                VenueCode = b.Venue?.Code ?? string.Empty,
                Location = b.Venue?.Location ?? string.Empty,
                StartTime = b.StartTime,
                EndTime = b.EndTime,
                Purpose = b.Purpose,
                DocumentType = b.DocumentType,
                DocumentUrl = b.DocumentUrl,
                Status = b.Status,
                RequiredFeatures = b.RequiredFeatures,
                CreatedAt = b.CreatedAt
            };
        }
    }
}
