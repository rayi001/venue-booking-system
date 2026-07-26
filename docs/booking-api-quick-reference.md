# Booking API Quick Reference

## ?? Quick Start

Base URL: `https://your-domain.com/api/booking`

All endpoints require JWT token in Authorization header (except check-availability).

---

## ?? Endpoints

### 1. Check Availability
```http
POST /api/booking/check-availability
Content-Type: application/json

{
  "venueId": "guid",
  "startTime": "2025-01-27T09:00:00Z",
  "endTime": "2025-01-27T11:00:00Z",
  "requiredFeatureIds": ["guid1", "guid2"]
}
```

**Response:**
```json
{
  "isAvailable": true,
  "reason": "Room is available for booking.",
  "conflictType": null
}
```

---

### 2. Create Single Booking
```http
POST /api/booking
Authorization: Bearer {token}
Content-Type: application/json

{
  "venueId": "guid",
  "startTime": "2025-01-27T09:00:00Z",
  "endTime": "2025-01-27T11:00:00Z",
  "purpose": "Team Meeting",
  "documentType": "Meeting",
  "requiredFeatureIds": ["guid1"]
}
```

---

### 3. Create Recurring Booking
```http
POST /api/booking/recurring
Authorization: Bearer {token}
Content-Type: application/json

{
  "venueId": "guid",
  "startDate": "2025-02-01",
  "endDate": "2025-05-01",
  "startTime": "09:00:00",
  "endTime": "11:00:00",
  "dayOfWeek": 2,
  "purpose": "Weekly Lecture",
  "documentType": "Academic Lecture",
  "requiredFeatureIds": ["guid1"]
}
```

**Day of Week:** 0=Sunday, 1=Monday, 2=Tuesday... 6=Saturday

---

### 4. Get My Bookings
```http
GET /api/booking/my-bookings
Authorization: Bearer {token}
```

---

### 5. Get Booking by ID
```http
GET /api/booking/{id}
Authorization: Bearer {token}
```

---

### 6. Update Booking
```http
PUT /api/booking/{id}
Authorization: Bearer {token}
Content-Type: application/json

{
  "startTime": "2025-01-27T10:00:00Z",
  "endTime": "2025-01-27T12:00:00Z",
  "purpose": "Updated purpose",
  "documentType": "Conference",
  "requiredFeatureIds": ["guid1"]
}
```

---

### 7. Cancel Booking
```http
PUT /api/booking/{id}/cancel
Authorization: Bearer {token}
```

---

### 8. Get Pending Bookings (Admin Only)
```http
GET /api/booking/pending
Authorization: Bearer {admin_token}
```

---

### 9. Approve Booking (Admin Only)
```http
POST /api/booking/{id}/approve
Authorization: Bearer {admin_token}
Content-Type: application/json

{
  "notes": "Optional approval notes"
}
```

---

### 10. Reject Booking (Admin Only)
```http
POST /api/booking/{id}/reject
Authorization: Bearer {admin_token}
Content-Type: application/json

{
  "reason": "Required: reason for rejection"
}
```

---

### 11. Get All Bookings (Admin Only)
```http
GET /api/booking/all
Authorization: Bearer {admin_token}
```

---

### 12. Get Statistics (Admin Only)
```http
GET /api/booking/statistics
Authorization: Bearer {admin_token}
```

**Response:**
```json
{
  "totalBookings": 150,
  "confirmedBookings": 120,
  "cancelledBookings": 15,
  "activeVenues": 10,
  "topVenues": [
    {
      "venueName": "Lecture Room A101",
      "bookingCount": 45
    }
  ]
}
```

---

## ?? Roles & Permissions

| Endpoint | Student | Lecturer | Admin |
|----------|---------|----------|-------|
| Check Availability | ? | ? | ? |
| Create Booking | ? | ? | ? |
| Recurring Booking | ? | ? | ? |
| My Bookings | ? | ? | ? |
| Get by ID | ? | ? | ? |
| Update Own | ? | ? | ? |
| Cancel Own | ? | ? | ? |
| View Pending | ? | ? | ? |
| Approve | ? | ? | ? |
| Reject | ? | ? | ? |
| View All | ? | ? | ? |
| Statistics | ? | ? | ? |

---

## ?? Email Notifications

Automatic emails sent for:
- ?? Booking created ? Confirmation email
- ?? Booking approved ? Approval notification
- ?? Booking rejected ? Rejection with reason
- ?? Booking updated ? Change summary
- ?? Booking cancelled ? Cancellation confirmation

---

## ?? Common Error Responses

### 400 Bad Request
```json
{
  "message": "End time must be after start time."
}
```

### 401 Unauthorized
```json
{
  "message": "Invalid user claims."
}
```

### 403 Forbidden
```json
{
  "message": "You are not authorized to update this booking."
}
```

### 404 Not Found
```json
{
  "message": "Booking not found."
}
```

---

## ?? Document Types

Available values:
- `Academic Lecture`
- `Lab Session`
- `Exam`
- `Conference`
- `Seminar`
- `Meeting`
- `Special Event`
- `Other`

---

## ?? Conflict Types

When availability check fails:
- `Time` - Invalid time range
- `Venue` - Venue doesn't exist
- `Maintenance` - Venue under maintenance
- `Features` - Required features not available
- `Timetable` - Conflict with class schedule
- `Booking` - Another confirmed booking exists

---

## ?? Tips

1. **Always check availability first** before creating bookings
2. **Use recurring bookings** for regular schedules (saves API calls)
3. **Pending bookings** require admin approval before confirmation
4. **Booking updates** re-validate availability automatically
5. **Email failures** won't block booking operations
6. **Audit logs** track all booking changes (admin view)

---

*Generated: January 26, 2025*
