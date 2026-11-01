using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Interfaces.Email;
using VenueBookingSystem.Domain.Entities;
using VenueBookingSystem.Infrastructure.Data;

namespace VenueBookingSystem.Infrastructure.Services
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IVenueAvailabilityCacheService _cacheService;

        public BookingService(ApplicationDbContext context, IEmailService emailService, IVenueAvailabilityCacheService cacheService)
        {
            _context = context;
            _emailService = emailService;
            _cacheService = cacheService;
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
                RequiredFeatures = featureNames ?? string.Empty,
                IsRecurring = false,
                IsReminderSent = false,
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                await _context.Bookings.AddAsync(booking);
                await _context.SaveChangesAsync();
                _cacheService.InvalidateCache(booking.VenueId, booking.StartTime.Date);
            }
            catch (DbUpdateException dbEx)
            {
                var innerMsg = dbEx.InnerException?.Message ?? dbEx.Message;
                throw new InvalidOperationException($"Failed to save booking: {innerMsg}");
            }

            var result = (await GetBookingByIdAsync(booking.Id))!;

            // Send confirmation email
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user != null && !string.IsNullOrEmpty(user.Email))
                {
                    await _emailService.SendBookingConfirmationAsync(
                        user.Email,
                        user.FirstName,
                        venue.Name,
                        booking.StartTime,
                        booking.EndTime,
                        booking.Id.ToString().Substring(0, 8).ToUpper()
                    );
                }
            }
            catch (Exception)
            {
                // Log but don't fail booking creation if email fails
            }

            return result;
        }

        public async Task<List<BookingDto>> GetUserBookingsAsync(Guid userId)
        {
            var user = await _context.Users.AsNoTracking().Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null) return new List<BookingDto>();

            var isAdmin = user.Role?.Name == "Administrator" || user.RoleId == 1;

            IQueryable<Booking> query = _context.Bookings
                .AsNoTracking()
                .Include(b => b.User)
                .Include(b => b.Venue);

            if (isAdmin)
            {
                var allBookings = await query
                    .OrderByDescending(b => b.StartTime)
                    .ToListAsync();
                return allBookings.Select(MapToBookingDto).ToList();
            }

            // Lecturer isolation: strictly match bookings for the logged-in lecturer using First Name, Last Name, or Email
            var userEmail = (user.Email ?? "").Trim().ToLowerInvariant();
            var firstName = (user.FirstName ?? "").Trim().ToLowerInvariant();
            var lastName = (user.LastName ?? "").Trim().ToLowerInvariant();

            var candidateBookings = await query
                .OrderByDescending(b => b.StartTime)
                .ToListAsync();

            var userSpecificBookings = candidateBookings
                .Where(b => IsBookingForLecturer(b, userId, userEmail, firstName, lastName))
                .ToList();

            // Strictly return this lecturer's bookings only (if 0 bookings, return empty list - NEVER return all bookings!)
            return userSpecificBookings.Select(MapToBookingDto).ToList();
        }

        private static bool IsBookingForLecturer(Booking b, Guid userId, string email, string firstName, string lastName)
        {
            if (b.UserId == userId) return true;
            if (!string.IsNullOrEmpty(email) && b.User?.Email != null && string.Equals(b.User.Email.Trim(), email, StringComparison.OrdinalIgnoreCase))
                return true;

            var purpose = (b.Purpose ?? "").Trim();
            if (string.IsNullOrEmpty(purpose)) return false;

            // Direct email match in purpose
            if (!string.IsNullOrEmpty(email) && purpose.IndexOf(email, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            // Full name match anywhere in purpose
            var fullName = $"{firstName} {lastName}".Trim();
            if (fullName.Length >= 4 && purpose.IndexOf(fullName, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            // Check lecturer name inside parentheses at the end of purpose e.g. "Lecture: SOFT708 ... (Havea Fonua)"
            int lastOpenParen = purpose.LastIndexOf('(');
            int lastCloseParen = purpose.LastIndexOf(')');
            if (lastOpenParen >= 0 && lastCloseParen > lastOpenParen)
            {
                var lecturerInParen = purpose.Substring(lastOpenParen + 1, lastCloseParen - lastOpenParen - 1).Trim();
                if (lecturerInParen.Length > 0)
                {
                    // Full name match in parentheses
                    if (fullName.Length >= 4 && lecturerInParen.IndexOf(fullName, StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;

                    // Both first name and last name match inside lecturer parenthesis
                    if (firstName.Length >= 2 && lastName.Length >= 2 &&
                        lecturerInParen.IndexOf(firstName, StringComparison.OrdinalIgnoreCase) >= 0 &&
                        lecturerInParen.IndexOf(lastName, StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;

                    // Last name match within lecturer parenthesis
                    if (lastName.Length >= 3 && lecturerInParen.IndexOf(lastName, StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;

                    // Email prefix match within lecturer parenthesis
                    var emailPrefix = email.Contains('@') ? email.Split('@')[0] : email;
                    if (emailPrefix.Length >= 3 && lecturerInParen.IndexOf(emailPrefix, StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
            }

            return false;
        }

        public async Task<List<BookingDto>> GetAllBookingsAsync()
        {
            var bookings = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.User)
                .Include(b => b.Venue)
                .OrderByDescending(b => b.StartTime)
                .ToListAsync();

            return bookings.Select(MapToBookingDto).ToList();
        }

        public async Task<bool> CancelBookingAsync(Guid userId, Guid bookingId, bool isAdmin = false)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null) return false;

            if (!isAdmin && booking.UserId != userId)
            {
                throw new UnauthorizedAccessException("You are not authorized to cancel this booking.");
            }

            if (booking.Status == "Cancelled")
            {
                throw new InvalidOperationException("Booking is already cancelled.");
            }

            booking.Status = "Cancelled";
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            _cacheService.InvalidateCache(booking.VenueId, booking.StartTime.Date);

            // Send cancellation email
            try
            {
                if (booking.User != null && !string.IsNullOrEmpty(booking.User.Email))
                {
                    await _emailService.SendBookingCancelledAsync(
                        booking.User.Email,
                        booking.User.FirstName,
                        booking.Venue?.Name ?? "Venue",
                        booking.StartTime,
                        booking.EndTime,
                        booking.Id.ToString().Substring(0, 8).ToUpper()
                    );
                }
            }
            catch (Exception)
            {
                // Log but don't fail cancellation if email fails
            }

            return true;
        }

        public async Task<BookingDto> UpdateBookingAsync(Guid userId, Guid bookingId, UpdateBookingRequest request, bool isAdmin = false)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
                throw new Exception("Booking not found.");

            if (!isAdmin && booking.UserId != userId)
                throw new UnauthorizedAccessException("You are not authorized to update this booking.");

            if (booking.Status == "Cancelled")
                throw new InvalidOperationException("Cannot update a cancelled booking.");

            if (booking.Status == "Rejected")
                throw new InvalidOperationException("Cannot update a rejected booking.");

            // Check if venue is available for new time slot (excluding current booking)
            var availabilityCheck = new CheckAvailabilityRequest
            {
                VenueId = booking.VenueId,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                RequiredFeatureIds = request.RequiredFeatureIds
            };

            // Temporarily store old times to exclude current booking from conflict check
            var oldStart = booking.StartTime;
            var oldEnd = booking.EndTime;
            booking.StartTime = DateTime.MaxValue; // Temporary to avoid self-conflict
            booking.EndTime = DateTime.MaxValue;

            var availability = await CheckAvailabilityAsync(availabilityCheck);

            // Restore times
            booking.StartTime = oldStart;
            booking.EndTime = oldEnd;

            if (!availability.IsAvailable)
                throw new InvalidOperationException(availability.Reason);

            // Update booking
            booking.StartTime = request.StartTime;
            booking.EndTime = request.EndTime;
            booking.Purpose = request.Purpose.Trim();
            booking.DocumentType = string.IsNullOrWhiteSpace(request.DocumentType) ? "Academic Lecture" : request.DocumentType.Trim();

            if (request.RequiredFeatureIds != null && request.RequiredFeatureIds.Count > 0)
            {
                var names = await _context.Features
                    .Where(f => request.RequiredFeatureIds.Contains(f.Id))
                    .Select(f => f.Name)
                    .ToListAsync();
                booking.RequiredFeatures = string.Join(", ", names);
            }
            else
            {
                booking.RequiredFeatures = string.Empty;
            }

            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var result = (await GetBookingByIdAsync(booking.Id))!;

            // Send update email
            try
            {
                if (booking.User != null && !string.IsNullOrEmpty(booking.User.Email))
                {
                    await _emailService.SendBookingUpdatedAsync(
                        booking.User.Email,
                        booking.User.FirstName,
                        booking.Venue?.Name ?? "Venue",
                        oldStart,
                        oldEnd,
                        request.StartTime,
                        request.EndTime,
                        booking.Id.ToString().Substring(0, 8).ToUpper()
                    );
                }
            }
            catch (Exception)
            {
                // Log but don't fail update if email fails
            }

            return result;
        }

        public async Task<List<BookingDto>> GetPendingBookingsAsync()
        {
            var bookings = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.User)
                .Include(b => b.Venue)
                .Where(b => b.Status == "Pending")
                .OrderBy(b => b.CreatedAt)
                .ToListAsync();

            return bookings.Select(MapToBookingDto).ToList();
        }

        public async Task<BookingDto?> GetBookingByIdAsync(Guid bookingId)
        {
            var booking = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.User)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            return booking == null ? null : MapToBookingDto(booking);
        }

        public async Task<BookingDto> ApproveBookingAsync(Guid bookingId, Guid approvedBy, ApproveBookingRequest? request = null)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
                throw new Exception("Booking not found.");

            if (booking.Status != "Pending")
                throw new InvalidOperationException($"Cannot approve booking with status '{booking.Status}'. Only pending bookings can be approved.");

            // Final availability check before approval
            var availabilityCheck = new CheckAvailabilityRequest
            {
                VenueId = booking.VenueId,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime
            };

            // Temporarily set booking to far future to exclude it from conflict check
            var oldStart = booking.StartTime;
            var oldEnd = booking.EndTime;
            booking.StartTime = DateTime.MaxValue;
            booking.EndTime = DateTime.MaxValue;

            var availability = await CheckAvailabilityAsync(availabilityCheck);

            booking.StartTime = oldStart;
            booking.EndTime = oldEnd;

            if (!availability.IsAvailable)
                throw new InvalidOperationException($"Cannot approve: {availability.Reason}");

            booking.Status = "Confirmed";
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var result = (await GetBookingByIdAsync(booking.Id))!;

            // Send approval email
            try
            {
                if (booking.User != null && !string.IsNullOrEmpty(booking.User.Email))
                {
                    await _emailService.SendBookingApprovedAsync(
                        booking.User.Email,
                        booking.User.FirstName,
                        booking.Venue?.Name ?? "Venue",
                        oldStart,
                        oldEnd,
                        booking.Id.ToString().Substring(0, 8).ToUpper()
                    );
                }
            }
            catch (Exception)
            {
                // Log but don't fail approval if email fails
            }

            return result;
        }

        public async Task<BookingDto> RejectBookingAsync(Guid bookingId, Guid rejectedBy, RejectBookingRequest request)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
                throw new Exception("Booking not found.");

            if (booking.Status != "Pending")
                throw new InvalidOperationException($"Cannot reject booking with status '{booking.Status}'. Only pending bookings can be rejected.");

            if (string.IsNullOrWhiteSpace(request.Reason))
                throw new ArgumentException("Rejection reason is required.");

            booking.Status = "Rejected";
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var result = (await GetBookingByIdAsync(booking.Id))!;

            // Send rejection email
            try
            {
                if (booking.User != null && !string.IsNullOrEmpty(booking.User.Email))
                {
                    await _emailService.SendBookingRejectedAsync(
                        booking.User.Email,
                        booking.User.FirstName,
                        booking.Venue?.Name ?? "Venue",
                        booking.StartTime,
                        booking.EndTime,
                        request.Reason
                    );
                }
            }
            catch (Exception)
            {
                // Log but don't fail rejection if email fails
            }

            return result;
        }

        public async Task<RecurringBookingResultDto> CreateRecurringBookingAsync(Guid userId, CreateRecurringBookingRequest request)
        {
            if (request.StartDate >= request.EndDate)
                throw new ArgumentException("End date must be after start date.");

            if (request.StartTime >= request.EndTime)
                throw new ArgumentException("End time must be after start time.");

            var venue = await _context.Venues.FindAsync(request.VenueId);
            if (venue == null)
                throw new Exception("Venue not found.");

            var groupId = Guid.NewGuid().ToString();
            var createdBookings = new List<BookingDto>();
            var skippedDates = new List<string>();

            string featureNames = string.Empty;
            if (request.RequiredFeatureIds != null && request.RequiredFeatureIds.Count > 0)
            {
                var names = await _context.Features
                    .Where(f => request.RequiredFeatureIds.Contains(f.Id))
                    .Select(f => f.Name)
                    .ToListAsync();
                featureNames = string.Join(", ", names);
            }

            // Iterate through all dates in range
            var currentDate = request.StartDate.Date;
            while (currentDate <= request.EndDate.Date)
            {
                if (currentDate.DayOfWeek == request.DayOfWeek)
                {
                    var bookingStart = currentDate.Add(request.StartTime);
                    var bookingEnd = currentDate.Add(request.EndTime);

                    // Check availability
                    var availabilityCheck = new CheckAvailabilityRequest
                    {
                        VenueId = request.VenueId,
                        StartTime = bookingStart,
                        EndTime = bookingEnd,
                        RequiredFeatureIds = request.RequiredFeatureIds
                    };

                    var availability = await CheckAvailabilityAsync(availabilityCheck);

                    if (availability.IsAvailable)
                    {
                        var booking = new Booking
                        {
                            Id = Guid.NewGuid(),
                            UserId = userId,
                            VenueId = request.VenueId,
                            StartTime = bookingStart,
                            EndTime = bookingEnd,
                            Purpose = request.Purpose.Trim(),
                            DocumentType = string.IsNullOrWhiteSpace(request.DocumentType) ? "Academic Lecture" : request.DocumentType.Trim(),
                            Status = "Confirmed",
                            RequiredFeatures = featureNames,
                            IsRecurring = true,
                            RecurringGroupId = groupId,
                            CreatedAt = DateTime.UtcNow
                        };

                        await _context.Bookings.AddAsync(booking);
                        createdBookings.Add(MapToBookingDto(booking));
                    }
                    else
                    {
                        skippedDates.Add($"{currentDate:yyyy-MM-dd}: {availability.Reason}");
                    }
                }

                currentDate = currentDate.AddDays(1);
            }

            await _context.SaveChangesAsync();

            return new RecurringBookingResultDto
            {
                RecurringGroupId = groupId,
                TotalBookingsCreated = createdBookings.Count,
                Bookings = createdBookings,
                SkippedDates = skippedDates
            };
        }

        public async Task<BookingStatisticsDto> GetStatisticsAsync()
        {
            var totalBookings = await _context.Bookings.AsNoTracking().CountAsync();
            var confirmedBookings = await _context.Bookings.AsNoTracking().CountAsync(b => b.Status == "Confirmed");
            var cancelledBookings = await _context.Bookings.AsNoTracking().CountAsync(b => b.Status == "Cancelled");
            var pendingBookings = await _context.Bookings.AsNoTracking().CountAsync(b => b.Status == "Pending");
            var activeVenues = await _context.Venues.AsNoTracking().CountAsync(v => !v.IsUnderMaintenance);

            var topVenues = await _context.Bookings
                .AsNoTracking()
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
                PendingBookings = pendingBookings,
                ConfirmedBookings = confirmedBookings,
                CancelledBookings = cancelledBookings,
                ActiveVenues = activeVenues,
                TopVenues = topVenues
            };
        }

        public async Task<BookingDto> ReallocateBookingAsync(Guid bookingId, Guid newVenueId, string? adminComment, Guid adminUserId)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
                throw new Exception("Booking not found.");

            var newVenue = await _context.Venues.FirstOrDefaultAsync(v => v.Id == newVenueId);
            if (newVenue == null)
                throw new Exception("Destination classroom not found.");

            if (newVenue.IsUnderMaintenance)
                throw new InvalidOperationException($"Destination room '{newVenue.Name}' is under maintenance.");

            // Check availability of new venue
            var hasConflict = await _context.Bookings.AnyAsync(b =>
                b.Id != bookingId &&
                b.VenueId == newVenueId &&
                b.Status == "Confirmed" &&
                b.StartTime < booking.EndTime &&
                b.EndTime > booking.StartTime);

            if (hasConflict)
            {
                throw new InvalidOperationException($"Destination room '{newVenue.Name}' already has a conflicting reservation during this time slot.");
            }

            var oldVenueName = booking.Venue?.Name ?? "Original Room";
            booking.VenueId = newVenueId;
            booking.Venue = newVenue;
            booking.Status = "Confirmed";
            if (!string.IsNullOrWhiteSpace(adminComment))
            {
                booking.Purpose = $"[Reallocated from {oldVenueName} - Admin Note: {adminComment}] {booking.Purpose}";
            }
            else
            {
                booking.Purpose = $"[Reallocated from {oldVenueName}] {booking.Purpose}";
            }
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return MapToBookingDto(booking);
        }

        public async Task<bool> CancelBookingWithCommentAsync(Guid bookingId, string adminComment, Guid adminUserId)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null) return false;

            booking.Status = "Cancelled";
            if (!string.IsNullOrWhiteSpace(adminComment))
            {
                booking.Purpose = $"[Admin Cancel Comment: {adminComment}] {booking.Purpose}";
            }
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<int> SendUpcomingBookingRemindersAsync()
        {
            var now = DateTime.UtcNow;
            var windowEnd = now.AddHours(24);

            var upcomingBookings = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Venue)
                .Where(b => b.Status == "Confirmed" 
                            && !b.IsReminderSent 
                            && b.StartTime > now 
                            && b.StartTime <= windowEnd)
                .ToListAsync();

            int remindersSent = 0;
            foreach (var booking in upcomingBookings)
            {
                if (booking.User != null && booking.Venue != null)
                {
                    await _emailService.SendUpcomingBookingReminderAsync(
                        booking.User.Email,
                        booking.User.FirstName,
                        booking.Venue.Name,
                        booking.StartTime,
                        booking.EndTime,
                        booking.Purpose);

                    booking.IsReminderSent = true;
                    remindersSent++;
                }
            }

            if (remindersSent > 0)
            {
                await _context.SaveChangesAsync();
            }

            return remindersSent;
        }

        public async Task<bool> SendBookingReminderAsync(Guid bookingId)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null || booking.User == null || booking.Venue == null)
            {
                return false;
            }

            await _emailService.SendUpcomingBookingReminderAsync(
                booking.User.Email,
                booking.User.FirstName,
                booking.Venue.Name,
                booking.StartTime,
                booking.EndTime,
                booking.Purpose);

            booking.IsReminderSent = true;
            booking.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<UtilizationReportDto> GetUtilizationReportAsync()
        {
            var venues = await _context.Venues.ToListAsync();
            var allBookings = await _context.Bookings.Include(b => b.Venue).ToListAsync();

            const double standardOperatingHoursPerMonth = 360.0;

            var venueUtilizationList = new List<VenueUtilizationDto>();
            foreach (var v in venues)
            {
                var venueBookings = allBookings.Where(b => b.VenueId == v.Id && b.Status == "Confirmed").ToList();
                double totalHours = 0;
                foreach (var b in venueBookings)
                {
                    var duration = (b.EndTime - b.StartTime).TotalHours;
                    if (duration > 0) totalHours += duration;
                }

                double utilPercent = Math.Min(100.0, Math.Round((totalHours / standardOperatingHoursPerMonth) * 100.0, 1));
                if (venueBookings.Count > 0 && totalHours > 0 && utilPercent == 0) utilPercent = 1.0;

                venueUtilizationList.Add(new VenueUtilizationDto
                {
                    VenueId = v.Id,
                    VenueName = v.Name,
                    VenueCode = v.Code,
                    Location = v.Location,
                    Capacity = v.Capacity,
                    TotalBookings = venueBookings.Count,
                    TotalHoursBooked = Math.Round(totalHours, 1),
                    UtilizationPercentage = utilPercent
                });
            }

            venueUtilizationList = venueUtilizationList.OrderByDescending(vu => vu.UtilizationPercentage).ToList();

            var hourlyDistribution = new Dictionary<int, int>();
            for (int h = 8; h <= 18; h++) hourlyDistribution[h] = 0;

            var confirmedBookings = allBookings.Where(b => b.Status == "Confirmed").ToList();
            foreach (var b in confirmedBookings)
            {
                int startHour = b.StartTime.Hour;
                int endHour = b.EndTime.Hour;
                if (endHour <= startHour) endHour = startHour + 1;

                for (int h = startHour; h < endHour; h++)
                {
                    if (hourlyDistribution.ContainsKey(h))
                    {
                        hourlyDistribution[h]++;
                    }
                }
            }

            int totalConfirmedCount = Math.Max(1, confirmedBookings.Count);
            var peakHoursList = new List<PeakHourDto>();
            string busiestSlot = "09:00 - 10:00";
            int maxCount = -1;

            foreach (var kvp in hourlyDistribution.OrderBy(k => k.Key))
            {
                string slotLabel = $"{kvp.Key:D2}:00 - {(kvp.Key + 1):D2}:00";
                double pct = Math.Round(((double)kvp.Value / totalConfirmedCount) * 100.0, 1);
                peakHoursList.Add(new PeakHourDto
                {
                    HourSlot = slotLabel,
                    BookingCount = kvp.Value,
                    PercentageOfTotalBookings = pct
                });

                if (kvp.Value > maxCount)
                {
                    maxCount = kvp.Value;
                    busiestSlot = slotLabel;
                }
            }

            int totalBookingsCount = allBookings.Count;
            int cancelledCount = allBookings.Count(b => b.Status == "Cancelled");
            int pendingCount = allBookings.Count(b => b.Status == "Pending");
            int confirmedCount = allBookings.Count(b => b.Status == "Confirmed");

            double cancelRatePct = totalBookingsCount > 0
                ? Math.Round(((double)cancelledCount / totalBookingsCount) * 100.0, 1)
                : 0.0;

            double overallAvgUtil = venueUtilizationList.Count > 0
                ? Math.Round(venueUtilizationList.Average(v => v.UtilizationPercentage), 1)
                : 0.0;

            return new UtilizationReportDto
            {
                OverallAverageUtilizationPercentage = overallAvgUtil,
                BusiestPeakHour = busiestSlot,
                OverallCancellationRatePercentage = cancelRatePct,
                RoomUtilization = venueUtilizationList,
                PeakHours = peakHoursList,
                CancellationStats = new CancellationStatsDto
                {
                    TotalBookings = totalBookingsCount,
                    ConfirmedCount = confirmedCount,
                    CancelledCount = cancelledCount,
                    PendingCount = pendingCount,
                    CancellationRatePercentage = cancelRatePct
                }
            };
        }

        private static BookingDto MapToBookingDto(Booking b)
        {
            var imageUrls = new List<string>();
            if (b.Venue != null && !string.IsNullOrEmpty(b.Venue.ImageUrls))
            {
                try
                {
                    imageUrls = System.Text.Json.JsonSerializer.Deserialize<List<string>>(b.Venue.ImageUrls) ?? new List<string>();
                }
                catch { }
            }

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
                VenueImageUrl = imageUrls.FirstOrDefault(),
                VenueImageUrls = imageUrls,
                StartTime = b.StartTime,
                EndTime = b.EndTime,
                Purpose = b.Purpose,
                DocumentType = b.DocumentType,
                DocumentUrl = b.DocumentUrl,
                Status = b.Status,
                RequiredFeatures = b.RequiredFeatures,
                IsReminderSent = b.IsReminderSent,
                CreatedAt = b.CreatedAt
            };
        }
    }
}
