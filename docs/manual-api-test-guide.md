# Venue Booking System Manual API Test Guide

This guide is for beginner human testers. It explains how to test the whole solution step by step using the browser and Swagger.

---

## 1) Start the application

Start these projects:

- `VenueBookingSystem.Api`
- `VenueBookingSystem.Web`

If you want to test email sending, also start one of these:

- `smtp4dev`
- `MailHog`

---

## 2) Open the browser pages

Type these URLs in the browser:

- Web UI: `https://localhost:7300/`
- API Swagger: `https://localhost:7297/swagger`

---

## 3) Use the seeded test accounts

The system already creates sample accounts.

### Admin account
- Email: `admin@university.edu`
- Password: `Admin@123`

### Lecturer account
- Email: `lecturer1@university.edu`
- Password: `Admin@123`

---

## 4) Get an access token

1. Open Swagger.
2. Find `POST /api/Auth/login`.
3. Click `Try it out`.
4. Enter:

```json
{
  "email": "admin@university.edu",
  "password": "Admin@123"
}
```

5. Click `Execute`.
6. Copy the returned `accessToken`.
7. Click `Authorize` in Swagger.
8. Paste the token.

Use the admin token for admin-only endpoints.

---

## 5) Suggested testing order

Test the APIs in this order:

1. `Auth`
2. `EmailVerification`
3. `Feature`
4. `DocumentType`
5. `Venue`
6. `Booking`
7. `Timetable`
8. `AuditLog`
9. `User`

---

## 6) API test instructions

## A. `Auth` API

### A1. Login
Endpoint: `POST /api/Auth/login`

Sample body:
```json
{
  "email": "admin@university.edu",
  "password": "Admin@123"
}
```

Expected result:
- Access token returned
- Refresh token returned
- User details returned

### A2. Register a new user
Endpoint: `POST /api/Auth/register`

Sample body:
```json
{
  "email": "newlecturer@university.edu",
  "password": "Admin@123",
  "firstName": "New",
  "lastName": "Lecturer"
}
```

Expected result:
- User created
- Login tokens returned
- Verification email sent

### A3. Get current user
Endpoint: `GET /api/Auth/me`

Expected result:
- Current signed-in user details returned

### A4. Refresh token
Endpoint: `POST /api/Auth/refresh`

Sample body:
```json
{
  "refreshToken": "PASTE_REFRESH_TOKEN_HERE"
}
```

Expected result:
- New token set returned

### A5. Logout
Endpoint: `POST /api/Auth/logout`

Sample body:
```json
{
  "refreshToken": "PASTE_REFRESH_TOKEN_HERE"
}
```

Expected result:
- Logout success message

---

## B. `EmailVerification` API

### B1. Verify email
After registering a user, open the email in `smtp4dev` or `MailHog` and click the verification link.

Expected result:
- Browser redirects to success page
- Account becomes verified

### B2. Resend verification email
Endpoint: `POST /api/EmailVerification/resend`

Sample body:
```json
{
  "email": "newlecturer@university.edu"
}
```

Expected result:
- Verification email resent

---

## C. `Feature` API

### C1. Get all features
Endpoint: `GET /api/Feature`

Expected result:
- List of seeded features returned

### C2. Create a feature
Endpoint: `POST /api/Feature`

Admin only.

Sample body:
```json
{
  "name": "Projector Screen",
  "description": "Large projector screen"
}
```

Expected result:
- Feature created

---

## D. `DocumentType` API

### D1. Get all document types
Endpoint: `GET /api/DocumentType`

Expected result:
- List of document types returned

### D2. Create a document type
Endpoint: `POST /api/DocumentType`

Admin only.

Sample body:
```json
{
  "name": "Workshop Request",
  "description": "Booking request for a workshop"
}
```

Expected result:
- Document type created

### D3. Update a document type
Endpoint: `PUT /api/DocumentType/{id}`

Sample body:
```json
{
  "name": "Workshop Request Updated",
  "description": "Updated description",
  "isActive": true
}
```

Expected result:
- Document type updated

### D4. Delete a document type
Endpoint: `DELETE /api/DocumentType/{id}`

Expected result:
- Document type deleted

---

## E. `Venue` API

### E1. Get all venues
Endpoint: `GET /api/Venue`

Expected result:
- Seeded rooms returned

### E2. Filter venues
Example:

`GET /api/Venue?SearchQuery=Building%20A&MinCapacity=30&Type=Lecture%20Room`

Expected result:
- Matching rooms returned

### E3. Get one venue
Endpoint: `GET /api/Venue/{id}`

Expected result:
- One room returned

### E4. Create a venue
Endpoint: `POST /api/Venue`

Admin only.

Sample body:
```json
{
  "name": "Test Room X1",
  "code": "X1",
  "location": "Building X",
  "capacity": 25,
  "type": "Lecture Room",
  "imageUrls": [],
  "featureIds": [
    "f1111111-1111-1111-1111-111111111111",
    "f2222222-2222-2222-2222-222222222222"
  ]
}
```

Expected result:
- New room created

### E5. Update a venue
Endpoint: `PUT /api/Venue/{id}`

Expected result:
- Room updated

### E6. Toggle maintenance
Endpoint: `PUT /api/Venue/{id}/toggle-maintenance`

Expected result:
- Room switches between active and maintenance

### E7. Delete a venue
Endpoint: `DELETE /api/Venue/{id}`

Expected result:
- Room deleted

### E8. Upload room image
Endpoint: `POST /api/Venue/upload-image`

Upload an image file.

Expected result:
- Returns image URL

---

## F. `Booking` API

### F1. Check availability
Endpoint: `POST /api/Booking/check-availability`

Sample body:
```json
{
  "venueId": "e1111111-1111-1111-1111-111111111111",
  "startTime": "2026-08-10T09:00:00",
  "endTime": "2026-08-10T11:00:00",
  "requiredFeatureIds": [
    "f1111111-1111-1111-1111-111111111111"
  ]
}
```

Expected result:
- Availability status returned

### F2. Create booking
Endpoint: `POST /api/Booking`

Use lecturer or admin token.

Sample body:
```json
{
  "venueId": "e1111111-1111-1111-1111-111111111111",
  "startTime": "2026-08-10T09:00:00",
  "endTime": "2026-08-10T11:00:00",
  "purpose": "CS101 lecture",
  "documentType": "Academic Lecture",
  "requiredFeatureIds": [
    "f1111111-1111-1111-1111-111111111111"
  ],
  "recurringGroupId": null
}
```

Expected result:
- Booking created

### F3. Get my bookings
Endpoint: `GET /api/Booking/my-bookings`

Expected result:
- Only the signed-in user’s bookings returned

### F4. Get all bookings
Endpoint: `GET /api/Booking/all`

Admin only.

Expected result:
- All bookings returned

### F5. Update booking
Endpoint: `PUT /api/Booking/{id}`

Sample body:
```json
{
  "venueId": "e1111111-1111-1111-1111-111111111111",
  "startTime": "2026-08-10T10:00:00",
  "endTime": "2026-08-10T12:00:00",
  "purpose": "Updated lecture",
  "documentType": "Academic Lecture",
  "requiredFeatureIds": [
    "f1111111-1111-1111-1111-111111111111"
  ]
}
```

Expected result:
- Booking updated

### F6. Cancel booking
Endpoint: `POST /api/Booking/{id}/cancel`
or
`PUT /api/Booking/{id}/cancel`

Expected result:
- Booking cancelled

### F7. Approve booking
Endpoint: `POST /api/Booking/{id}/approve`

Admin only.

Sample body:
```json
{}
```

Expected result:
- Booking confirmed

### F8. Reject booking
Endpoint: `POST /api/Booking/{id}/reject`

Admin only.

Sample body:
```json
{
  "reason": "Venue already required for another class"
}
```

Expected result:
- Booking rejected

### F9. Recurring booking
Endpoint: `POST /api/Booking/recurring`

Sample body:
```json
{
  "venueId": "e1111111-1111-1111-1111-111111111111",
  "startDate": "2026-08-01T00:00:00",
  "endDate": "2026-09-30T00:00:00",
  "dayOfWeek": 1,
  "startTime": "09:00:00",
  "endTime": "11:00:00",
  "purpose": "Weekly lecture",
  "documentType": "Academic Lecture",
  "requiredFeatureIds": []
}
```

Expected result:
- Recurring bookings created, skipping conflicts

### F10. Upload booking document
Endpoint: `POST /api/Booking/upload-document`

Upload a file.

Expected result:
- Returns document URL

---

## G. `Timetable` API

### G1. Upload CSV timetable
Endpoint: `POST /api/Timetable/upload`

Use a CSV file with columns like this:

```csv
RoomCode,DayOfWeek,StartTime,EndTime,CourseCode,Description,LecturerName
A101,Monday,09:00,11:00,CS101,Intro to Programming,Dr. Smith
B201,Wednesday,13:00,15:00,IT205,Database Systems,Ms. Lee
```

Expected result:
- Rows imported

### G2. Get timetable for one venue
Endpoint: `GET /api/Timetable/venue/{venueId}`

Expected result:
- Timetable for one room returned

### G3. Get all timetable entries
Endpoint: `GET /api/Timetable/all`

Expected result:
- All timetable entries returned

### G4. Export timetable
Endpoint: `GET /api/Timetable/export?format=csv`

Other formats:
- `pdf`
- `html`
- `txt`
- `ics`

Optional filter:
- `&venueId={guid}`

Expected result:
- File download

---

## H. `AuditLog` API

### H1. Get audit logs
Endpoint: `GET /api/AuditLog?limit=100`

Admin only.

Expected result:
- Recent actions returned

---

## I. `User` API

### I1. Get current profile
Endpoint: `GET /api/user/profile`

Expected result:
- Current profile returned

### I2. Update profile
Endpoint: `PUT /api/user/profile`

Sample body:
```json
{
  "firstName": "Updated",
  "lastName": "Name",
  "email": "updated@university.edu",
  "profileImageUrl": "/uploads/avatars/sample.png"
}
```

Expected result:
- Profile updated

### I3. Upload avatar
Endpoint: `POST /api/user/upload-avatar`

Upload an image file.

Expected result:
- Returns avatar URL

### I4. Admin get all users
Endpoint: `GET /api/user`

Admin only.

Expected result:
- User list returned

### I5. Admin change role
Endpoint: `PUT /api/user/{id}/role`

Sample body:
```json
{
  "roleId": 2
}
```

Expected result:
- Role updated

### I6. Admin change status
Endpoint: `PUT /api/user/{id}/status`

Sample body:
```json
{
  "isActive": true
}
```

Expected result:
- User activated/deactivated

### I7. Admin delete user
Endpoint: `DELETE /api/user/{id}`

Expected result:
- User deleted

---

## 7) Email testing

If `smtp4dev` or `MailHog` is running:

1. Register a new user.
2. Check that the verification email arrives.
3. Click the email link.
4. Confirm the account becomes verified.
5. Test password reset if needed.

---

## 8) Sample test data

### Seeded admin
- `admin@university.edu`
- `Admin@123`

### Seeded lecturer
- `lecturer1@university.edu`
- `Admin@123`

### Seeded room codes
- `A101`
- `A102`
- `B201`
- `C101`

### Seeded features
Use `GET /api/Feature` first to copy the real IDs.

---

## 9) Final checks

After testing, confirm:

- Web UI loads
- Login works
- API requests succeed
- Timetable export downloads a file
- Booking approval/rejection sends email
- Audit logs show the actions
- Uploaded images still open correctly

---

## 10) Common errors

- `401 Unauthorized` = missing or expired token
- `403 Forbidden` = wrong role
- `CORS` error = API not running or wrong origin
- `NetworkError` = API not reachable
- `Email not received` = SMTP test server not running or wrong config
