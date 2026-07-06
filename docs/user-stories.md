# Venue Booking System - User Stories

## EPIC 1: Authentication & Security

### US-001: User Registration
* **Priority:** High
* **Story:** As a student or staff member, I want to register an account so that I can access the booking system.

### US-002: User Login
* **Priority:** High
* **Story:** As a user, I want to log in securely using my credentials so I can access my personalized dashboard.

### US-003: Role-based Access Control (RBAC)
* **Priority:** High
* **Story:** As an admin, I want to assign roles (e.g., Student, Lecturer, Facilities Manager, Admin) so that users only have access to the permissions and venues appropriate for their tier.

### US-004: Account Lockout (Brute-Force Protection)
* **Priority:** Critical
* **Story:** As a system, I must temporarily lock an account after a specified number of consecutive failed login attempts (e.g., 5 attempts) to prevent brute-force security attacks.

### US-005: Password Recovery
* **Priority:** High
* **Story:** As a user, I want to trigger a password reset link to my registered email so I can regain access if I forget my password.

### US-006: Single Sign-On (SSO) Integration
* **Priority:** Medium
* **Story:** As an enterprise user, I want to log in using my organizational credentials (e.g., Microsoft Entra ID or Google Workspace) so I do not have to manage a separate password.

### US-007: API Token Refresh
* **Priority:** Medium
* **Story:** As a client application (mobile/web), I want to use a refresh token to seamlessly extend the user's session in the background so they do not continuously lose their session or progress.

### US-008: User Email Verification
* **Priority:** High
* **Story:** As a newly registered user, I must verify my email address by clicking a secure link sent to my inbox so that the system can validate my identity and prevent spam accounts.

### US-009: Manual Password Provisioning (Admin Override)
* **Priority:** Medium
* **Story:** As an admin, I want to be able to manually generate and assign a temporary password for a user, so that they can still access the system if their automated email verification fails.

---

## EPIC 2: Venue Management

### US-010: Create Venue
* **Priority:** High
* **Story:** As an admin, I want to create new venues in the system (specifying name, location, and type) so that they become available for booking.

### US-011: Edit Venue Details
* **Priority:** Medium
* **Story:** As an admin, I want to update venue capacity and details so that the system accurately reflects any physical changes to the rooms.

### US-012: Assign Features to Venue
* **Priority:** Medium
* **Story:** As an admin, I want to assign specific equipment (e.g., Projector, Whiteboard, Video Conferencing) to venues.

### US-013: Venue Maintenance Mode
* **Priority:** Medium
* **Story:** As a facilities manager, I want to flag a venue as "Under Maintenance" to temporarily remove it from the available booking pool.

### US-014: View Venue List
* **Priority:** High
* **Story:** As a user, I want to browse a list of active venues to see what rooms exist in the facility.

### US-015: Advanced Venue Search & Filter
* **Priority:** High
* **Story:** As a user, I want to filter venues by capacity, available equipment, and room type (e.g., Lecture Room vs. Hall) so I can easily find a space that fits my specific needs.

---

## EPIC 3: Booking System

### US-016: Create Single Booking
* **Priority:** High
* **Story:** As a user, I want to select a date, time, and venue to create a booking.

### US-017: Prevent Overlapping Bookings
* **Priority:** Critical
* **Story:** As a system, I must automatically query existing constraints and prevent double-booking of any venue for overlapping time slots.

### US-018: Schedule Recurring Booking
* **Priority:** Medium
* **Story:** As a lecturer, I want to book a lecture room for a recurring schedule (e.g., every Tuesday for 12 weeks) in a single transaction.

### US-019: Update Existing Booking
* **Priority:** Medium
* **Story:** As a user, I want to modify the time slot or venue of an upcoming booking without having to cancel and recreate it.

### US-020: Cancel Booking
* **Priority:** Medium
* **Story:** As a user, I want to cancel my booking so that the venue becomes available for others to use.

### US-021: View My Bookings
* **Priority:** High
* **Story:** As a user, I want to see a list of my past and upcoming scheduled bookings on my dashboard.

### US-022: Booking Approval Workflow
* **Priority:** Medium
* **Story:** As a facilities manager, I want to review and manually approve or reject booking requests for restricted or high-capacity halls before they are finalized.

---

## EPIC 4: Timetable Management

### US-023: Upload Timetable File
* **Priority:** High
* **Story:** As an admin, I want to upload academic timetables in bulk (via CSV/Excel) to automatically populate standard lecture bookings.

### US-024: View Timetable Calendar
* **Priority:** High
* **Story:** As a user, I want to view venue schedules on a graphical calendar (daily, weekly, monthly views) to easily visually identify free slots.

### US-025: Export Timetable
* **Priority:** Low
* **Story:** As a user, I want to download timetable schedule data (e.g., PDF or iCal export) for offline viewing or integration with my personal calendar.

---

## EPIC 5: Communications & Notifications

### US-026: Booking Lifecycle Confirmations
* **Priority:** High
* **Story:** As a user, I want to receive an email or push notification when my booking is confirmed, modified, canceled, or rejected, so I have a reliable record of the transaction.

### US-027: Upcoming Booking Reminders
* **Priority:** Low
* **Story:** As a user, I want to receive a push notification or email reminder 24 hours before my booking starts to reduce no-shows.

---

## EPIC 6: Reporting & Analytics

### US-028: Resource Utilization Report
* **Priority:** Medium
* **Story:** As an admin, I want to generate reports on venue utilization rates, peak hours, and cancellation frequencies to help optimize campus space usage.

---

## EPIC 7: Performance & Infrastructure

### US-029: Prevent Race Conditions in Booking
* **Priority:** Critical
* **Story:** As a system, I must utilize database transactions and concurrency control (e.g., optimistic locking) to ensure two users cannot book the same room at the exact same millisecond.

### US-030: Cache Venue Availability
* **Priority:** Medium
* **Story:** As a system, I want to cache the daily venue availability status to reduce database load and improve user search speeds.

### US-031: System Event Audit Logs
* **Priority:** Medium
* **Story:** As a security admin, I want to track critical system activities (logins, role changes, booking cancellations by admins) with a timestamp and IP address to maintain an audit trail.

### US-032: System Health Monitoring
* **Priority:** Low
* **Story:** As a DevOps engineer, I want health check endpoints to monitor the status of the API, database connectivity, and caching services.

### US-033: API Pagination & Rate Limiting
* **Priority:** High
* **Story:** As a system, I must implement pagination and rate limits for listing endpoints (e.g., fetching venues or bookings) to ensure fast load times on mobile devices and protect the API from being overwhelmed.