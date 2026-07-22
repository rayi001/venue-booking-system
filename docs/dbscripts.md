-- ============================================================
-- VENUE BOOKING SYSTEM DATABASE
-- Version 2.0
-- PART 1
--
-- Included:
--   1. Database creation
--   2. Lookup tables
--   3. Users
--   4. Venues
--   5. Features
--   6. VenueFeatures
-- ============================================================

-- ============================================================
-- CREATE DATABASE
-- ============================================================

DROP DATABASE IF EXISTS vbs01;
CREATE DATABASE vbs01;

USE vbs01;

-- ============================================================
-- LOOKUP TABLES
-- ============================================================

-- ============================================================
-- Roles
-- ============================================================

CREATE TABLE Roles
(
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(50) NOT NULL UNIQUE,
	Description VARCHAR(255)
);

INSERT INTO Roles(Name)
VALUES
('Administrator'),
('Student'),
('Lecturer');

-- ============================================================
-- Venue Types
-- ============================================================

CREATE TABLE VenueTypes
(
    Id INT AUTO_INCREMENT PRIMARY KEY,

    Name VARCHAR(100) NOT NULL UNIQUE
);

INSERT INTO VenueTypes(Name)
VALUES
('Lecture Room'),
('Computer Lab'),
('Seminar Room'),
('Conference Room'),
('Board Room'),
('Auditorium'),
('Hall');

-- ============================================================
-- Booking Statuses
-- ============================================================

CREATE TABLE BookingStatuses
(
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(50) NOT NULL UNIQUE
);

INSERT INTO BookingStatuses(Name)
VALUES
('Pending'),
('Approved'),
('Rejected'),
('Cancelled'),
('Completed');
-- ============================================================
-- Booking Purposes
--
-- AdminOnly:
-- TRUE  = Only administrators can use this purpose
-- FALSE = Normal users can request it
--
-- Examples:
-- Maintenance, Cleaning and Renovation are admin-only
-- ============================================================

CREATE TABLE BookingPurposes
(
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(100) NOT NULL UNIQUE,
    Description VARCHAR(255) NULL,
    AdminOnly BOOLEAN NOT NULL DEFAULT FALSE,
    RequiresApproval BOOLEAN NOT NULL DEFAULT TRUE,
    IsActive BOOLEAN NOT NULL DEFAULT TRUE
);

INSERT INTO BookingPurposes
(
    Name,
    Description,
    AdminOnly,
    RequiresApproval
)
VALUES
(
    'Lecture',
    'Normal academic lecture',
    FALSE,
    TRUE
),
(
    'Seminar',
    'Academic seminar',
    FALSE,
    TRUE
),
(
    'Meeting',
    'Department or group meeting',
    FALSE,
    TRUE
),
(
    'Conference',
    'Conference or presentation',
    FALSE,
    TRUE
),
(
    'Examination',
    'Academic examination',
    FALSE,
    TRUE
),
(
    'Training',
    'Training session',
    FALSE,
    TRUE
),
(
    'Maintenance',
    'Venue maintenance work',
    TRUE,
    FALSE
),
(
    'Cleaning',
    'Cleaning activity',
    TRUE,
    FALSE
),
(
    'Renovation',
    'Building or room renovation',
    TRUE,
    FALSE
);

-- ============================================================
-- USERS TABLE
-- ============================================================

CREATE TABLE Users
(
    Id CHAR(36) PRIMARY KEY,
    Email VARCHAR(255) NOT NULL UNIQUE,
    PasswordHash VARCHAR(255) NOT NULL,
    FirstName VARCHAR(100) NOT NULL,
    LastName VARCHAR(100) NOT NULL,
    RoleId INT NOT NULL,
    -- Email verification
    IsEmailVerified BOOLEAN NOT NULL DEFAULT FALSE,
    -- Manual verification by administrator
    VerifiedBy CHAR(36) NULL,
    VerifiedAt DATETIME NULL,
    -- Password reset support
    -- Admin can assign temporary password
    -- User must change password after login
    MustChangePassword BOOLEAN NOT NULL DEFAULT FALSE,
    -- Account control
    IsActive BOOLEAN NOT NULL DEFAULT TRUE,
    -- Security controls
    FailedLoginAttempts INT NOT NULL DEFAULT 0,
    LockoutEnd DATETIME NULL,
    LastLoginAt DATETIME NULL,
	PasswordChangedAt DATETIME NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NULL
        ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT FK_Users_Roles
        FOREIGN KEY(RoleId)
        REFERENCES Roles(Id)
);

-- Self-referencing foreign key
-- Administrator who verified the account
ALTER TABLE Users
ADD CONSTRAINT FK_Users_VerifiedBy
FOREIGN KEY(VerifiedBy)
REFERENCES Users(Id)
ON DELETE SET NULL;

-- ============================================================
-- VENUES TABLE
-- ============================================================

CREATE TABLE Venues
(
    Id CHAR(36) PRIMARY KEY,
    Name VARCHAR(150) NOT NULL,
    Location VARCHAR(255) NOT NULL,
    Capacity INT NOT NULL,
    VenueTypeId INT NOT NULL,
    Description TEXT NULL,
    IsActive BOOLEAN NOT NULL DEFAULT TRUE,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NULL
        ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT FK_Venues_VenueTypes
        FOREIGN KEY(VenueTypeId)
        REFERENCES VenueTypes(Id)
);

-- ============================================================
-- FEATURES TABLE
--
-- Examples:
-- Projector
-- Whiteboard
-- Microphone
-- Air Conditioning
-- Computers
-- ============================================================

CREATE TABLE Features
(
    Id CHAR(36) PRIMARY KEY,
    Name VARCHAR(100) NOT NULL UNIQUE,
    Description TEXT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- ============================================================
-- VENUE FEATURES
--
-- Many-to-Many Relationship
--
-- One venue can have many features
-- One feature can belong to many venues
-- ============================================================

CREATE TABLE VenueFeatures
(
    VenueId CHAR(36) NOT NULL,
    FeatureId CHAR(36) NOT NULL,
    PRIMARY KEY
    (
        VenueId,
        FeatureId
    ),
    CONSTRAINT FK_VenueFeatures_Venue
        FOREIGN KEY(VenueId)
        REFERENCES Venues(Id)
        ON DELETE CASCADE,
    CONSTRAINT FK_VenueFeatures_Feature
        FOREIGN KEY(FeatureId)
        REFERENCES Features(Id)
        ON DELETE CASCADE
);

-- ============================================================
-- INDEXES
-- ============================================================

CREATE INDEX IX_Users_Email
ON Users(Email);
CREATE INDEX IX_Venues_Name
ON Venues(Name);
CREATE INDEX IX_Venues_Type
ON Venues(VenueTypeId);
CREATE INDEX IX_Features_Name
ON Features(Name);
-- ============================================================
-- END OF PART 1
-- ============================================================

-- ============================================================
-- VENUE BOOKING SYSTEM DATABASE
-- PART 2
--
-- Included:
--   1. Bookings
--   2. Foreign Keys
--   3. Indexes
--   4. AuditLogs
-- ============================================================

USE vbs01;

-- ============================================================
-- BOOKINGS TABLE
-- ============================================================

CREATE TABLE Bookings
(
    Id CHAR(36) PRIMARY KEY,
    -- Human-readable booking number
    -- Example: BK-2026-000001
    BookingReference VARCHAR(30) NOT NULL UNIQUE,
    UserId CHAR(36) NOT NULL,
    VenueId CHAR(36) NOT NULL,
    PurposeId INT NOT NULL,
    StatusId INT NOT NULL,
    StartTime DATETIME NOT NULL,
    EndTime DATETIME NOT NULL,
    -- Optional description
    Notes TEXT NULL,
    -- Recurring booking support
    -- IsRecurring BOOLEAN NOT NULL DEFAULT FALSE,
    -- RecurringGroupId CHAR(36) NULL,
    -- Approval tracking
    ApprovedBy CHAR(36) NULL,
    ApprovedAt DATETIME NULL,
	CancelledBy CHAR(36) NULL,
	CancelledAt DATETIME NULL,
   -- Early release support
    ReleasedAt DATETIME NULL,
    -- Cancellation tracking
    CancellationReason TEXT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NULL
        ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT FK_Bookings_User
        FOREIGN KEY(UserId)
        REFERENCES Users(Id)
        ON DELETE CASCADE,
    CONSTRAINT FK_Bookings_Venue
        FOREIGN KEY(VenueId)
        REFERENCES Venues(Id)
        ON DELETE CASCADE,
    CONSTRAINT FK_Bookings_Purpose
        FOREIGN KEY(PurposeId)
        REFERENCES BookingPurposes(Id),
    CONSTRAINT FK_Bookings_Status
        FOREIGN KEY(StatusId)
        REFERENCES BookingStatuses(Id),
    CONSTRAINT FK_Bookings_ApprovedBy
        FOREIGN KEY(ApprovedBy)
        REFERENCES Users(Id)
        ON DELETE SET NULL,
	CONSTRAINT FK_Bookings_CancelledBy
		FOREIGN KEY(CancelledBy)
		REFERENCES Users(Id)
		ON DELETE SET NULL
);

-- ============================================================
-- BOOKING VALIDATION CONSTRAINTS
-- ============================================================
-- End time must always be after start time
ALTER TABLE Bookings
ADD CONSTRAINT CHK_Booking_Time
CHECK (EndTime > StartTime);

-- ============================================================
-- INDEXES
-- ============================================================
-- Used when searching bookings by venue and time
-- Important for overlap checking

CREATE INDEX IX_Bookings_Venue_Time
ON Bookings
(
    VenueId,
    StartTime,
    EndTime
);

CREATE INDEX IX_Bookings_User
ON Bookings(UserId);

CREATE INDEX IX_Bookings_Status
ON Bookings(StatusId);

CREATE INDEX IX_Bookings_Purpose
ON Bookings(PurposeId);

CREATE INDEX IX_Bookings_DateRange
ON Bookings
(
    StartTime,
    EndTime
);

-- ============================================================
-- AUDIT LOGS
-- Records important system activities
-- Examples:
-- User registered
-- User verified
-- Booking approved
-- Booking cancelled
-- Password reset
-- ============================================================

CREATE TABLE AuditLogs
(
    Id CHAR(36) PRIMARY KEY,
    UserId CHAR(36) NULL,
    Action VARCHAR(255) NOT NULL,
    EntityName VARCHAR(100) NULL,
    EntityId CHAR(36) NULL,
    IpAddress VARCHAR(45) NULL,
    Details TEXT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_AuditLogs_User
        FOREIGN KEY(UserId)
        REFERENCES Users(Id)
        ON DELETE SET NULL
);

-- ============================================================
-- AUDIT LOG INDEXES
-- ============================================================

CREATE INDEX IX_AuditLogs_User
ON AuditLogs(UserId);
CREATE INDEX IX_AuditLogs_Entity
ON AuditLogs
(
    EntityName,
    EntityId
);

CREATE INDEX IX_AuditLogs_Date
ON AuditLogs(CreatedAt);
-- ============================================================
-- END OF PART 2
-- ============================================================
-- ============================================================
-- VENUE BOOKING SYSTEM DATABASE
-- PART 3
--
-- Included:
--   1. Seed data
--   2. Lookup verification
--   3. Stored procedure for overlap checking
--   4. Final comments
-- ============================================================

USE vbs01;
-- ============================================================
-- VERIFY LOOKUP DATA
-- ============================================================

SELECT * FROM Roles;
SELECT * FROM VenueTypes;
SELECT * FROM BookingStatuses;
SELECT * FROM BookingPurposes;

-- ============================================================
-- SAMPLE FEATURES
-- ============================================================

INSERT INTO Features
(
    Id,
    Name,
    Description
)
VALUES
(
    UUID(),
    'Projector',
    'HD projector for presentations'
),
(
    UUID(),
    'Whiteboard',
    'Writing board'
),
(
    UUID(),
    'Microphone',
    'Wireless microphone system'
),
(
    UUID(),
    'Computers',
    'Desktop computers available'
);

-- ============================================================
-- SAMPLE VENUES
-- ============================================================

INSERT INTO Venues
(
    Id,
    Name,
    Location,
    Capacity,
    VenueTypeId,
    Description
)
VALUES
(
    UUID(),
    'Lecture Room A',
    'Main Campus Building',
    80,
    1,
    'Large lecture room'
),
(
    UUID(),
    'Computer Lab 1',
    'Technology Building',
    40,
    2,
    'Computer laboratory'
),
(
    UUID(),
    'Conference Hall',
    'Administration Block',
    200,
    7,
    'Main conference facility'
);

-- ============================================================
-- SAMPLE VENUE FEATURES
-- ============================================================

INSERT INTO VenueFeatures
(
    VenueId,
    FeatureId
)
SELECT
v.Id,
f.Id
FROM Venues v
CROSS JOIN Features f
WHERE v.Name = 'Lecture Room A'
AND f.Name IN
(
'Projector',
'Whiteboard'
);

-- ============================================================
-- SAMPLE ADMIN USER
--
-- PasswordHash should be generated by your application.
-- This placeholder is only for testing.
-- ============================================================

INSERT INTO Users
(
    Id,
    Email,
    PasswordHash,
    FirstName,
    LastName,
    RoleId,
    IsEmailVerified
)
VALUES
(
    UUID(),
    'admin@vbs.local',
    'REPLACE_WITH_HASH',
    'System',
    'Administrator',
    1,
    TRUE
);

-- ============================================================
-- OVERLAP CHECKING STORED PROCEDURE
--
-- Usage:
--
-- CALL CheckVenueAvailability(
--      'venue-id',
--      '2026-07-20 09:00:00',
--      '2026-07-20 12:00:00'
-- );
--
-- Returns existing bookings if overlap exists.
-- Empty result = available.
-- ============================================================

DELIMITER $$

CREATE PROCEDURE CheckVenueAvailability
(
    IN p_VenueId CHAR(36),
    IN p_StartTime DATETIME,
    IN p_EndTime DATETIME
)

BEGIN
SELECT
    b.Id,
    b.BookingReference,
    b.StartTime,
    b.EndTime,
    bs.Name AS Status,
    bp.Name AS Purpose
FROM Bookings b
INNER JOIN BookingStatuses bs
ON b.StatusId = bs.Id
INNER JOIN BookingPurposes bp
ON b.PurposeId = bp.Id
WHERE
b.VenueId = p_VenueId
AND bs.Name IN
(
    'Pending',
    'Approved'
)

AND b.StartTime < p_EndTime
AND b.EndTime > p_StartTime;
END$$
DELIMITER ;

USE vbs01;

CREATE TABLE BookingSequences
(
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

DELIMITER $$

CREATE PROCEDURE CreateBookingSafe
(
    IN p_UserId CHAR(36),
    IN p_VenueId CHAR(36),
    IN p_PurposeId INT,
    IN p_StartTime DATETIME,
    IN p_EndTime DATETIME,
    IN p_Notes TEXT,
    IN p_ApprovedBy CHAR(36),      -- NULL for normal users
    IN p_IsAdministrator BOOLEAN   -- TRUE when called by an administrator
)
BEGIN

    DECLARE v_BookingId CHAR(36);
    DECLARE v_BookingReference VARCHAR(30);
    DECLARE v_BookingCount INT DEFAULT 0;
    DECLARE v_StatusId INT;
    DECLARE v_StatusName VARCHAR(50);
    DECLARE v_RequiresApproval BOOLEAN;
    DECLARE v_AdminOnly BOOLEAN;
    DECLARE v_IsActive BOOLEAN;
    DECLARE v_Sequence BIGINT;
    START TRANSACTION;
    -- ============================================
    -- Validate booking period
    -- ============================================

    IF p_EndTime <= p_StartTime THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT='End time must be greater than start time';
    END IF;

    -- ============================================
    -- Retrieve purpose information
    -- ============================================

    SELECT
        RequiresApproval,
        AdminOnly,
        IsActive
    INTO
        v_RequiresApproval,
        v_AdminOnly,
        v_IsActive
    FROM BookingPurposes
    WHERE Id = p_PurposeId;

    -- Purpose does not exist

    IF v_IsActive IS NULL THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT='Invalid booking purpose';
    END IF;

    -- Purpose disabled

    IF v_IsActive = FALSE THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT='Booking purpose is inactive';
    END IF;

    -- Maintenance / Cleaning / Renovation etc.

    IF v_AdminOnly = TRUE
       AND p_IsAdministrator = FALSE THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT='Only administrators can use this booking purpose';
    END IF;

    -- ============================================
    -- Prevent overlapping bookings
    -- ============================================

    SELECT COUNT(*)
    INTO v_BookingCount
    FROM Bookings b
    INNER JOIN BookingStatuses bs
        ON b.StatusId = bs.Id
    WHERE
        b.VenueId = p_VenueId
        AND bs.Name IN ('Pending','Approved')
        AND b.StartTime < p_EndTime
        AND b.EndTime > p_StartTime
    FOR UPDATE;

    IF v_BookingCount > 0 THEN
        ROLLBACK;
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT='Venue is already booked during the selected period';
    END IF;

    -- ============================================
    -- Determine booking status
    -- ============================================

    IF v_RequiresApproval THEN
        SET v_StatusName='Pending';
    ELSE
        SET v_StatusName='Approved';
    END IF;

    SELECT Id
    INTO v_StatusId
    FROM BookingStatuses
    WHERE Name=v_StatusName;

    -- ============================================
    -- Generate Booking Id
    -- ============================================

    SET v_BookingId = UUID();

    -- ============================================
    -- Generate Booking Reference
    -- Thread-safe
    -- ============================================

    INSERT INTO BookingSequences()
    VALUES();

    SET v_Sequence = LAST_INSERT_ID();

    SET v_BookingReference =
        CONCAT(
            'BK-',
            YEAR(CURRENT_DATE),
            '-',
            LPAD(v_Sequence,6,'0')
        );

    -- ============================================
    -- Create booking
    -- ============================================

    INSERT INTO Bookings
    (
        Id,
        BookingReference,
        UserId,
        VenueId,
        PurposeId,
        StatusId,
        StartTime,
        EndTime,
        Notes,
        ApprovedBy,
        ApprovedAt
    )
    VALUES
    (
        v_BookingId,
        v_BookingReference,
        p_UserId,
        p_VenueId,
        p_PurposeId,
        v_StatusId,
        p_StartTime,
        p_EndTime,
        p_Notes,

        CASE
            WHEN v_RequiresApproval = FALSE
            THEN p_ApprovedBy
            ELSE NULL
        END,

        CASE
            WHEN v_RequiresApproval = FALSE
            THEN CURRENT_TIMESTAMP
            ELSE NULL
        END
    );

    COMMIT;

    SELECT
        v_BookingId AS BookingId,
        v_BookingReference AS BookingReference,
        v_StatusName AS BookingStatus;
END$$

DELIMITER ;

-- ============================================================
-- VENUE BOOKING SYSTEM DATABASE
-- PART 5
--
-- Additional Enhancements:
--
-- 1. Email Verification Tokens
-- 2. Password Reset History
-- 3. Recurring Booking Management
-- 4. Reporting Views
-- ============================================================
USE vbs01;
-- ============================================================
-- 1. EMAIL VERIFICATION TOKENS
--
-- Supports:
--
-- User registers
-- System creates token
-- Email sends verification link
-- User verifies account
-- ============================================================

CREATE TABLE EmailVerificationTokens
(
    Id CHAR(36) PRIMARY KEY,
    UserId CHAR(36) NOT NULL,
    Token VARCHAR(255) NOT NULL UNIQUE,
    ExpiresAt DATETIME NOT NULL,
    UsedAt DATETIME NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_EmailVerification_User
        FOREIGN KEY(UserId)
        REFERENCES Users(Id)
        ON DELETE CASCADE
);

CREATE INDEX IX_EmailVerification_Token
ON EmailVerificationTokens(Token);
CREATE INDEX IX_EmailVerification_User
ON EmailVerificationTokens(UserId);

-- ============================================================
-- 2. PASSWORD RESET HISTORY
--
-- Tracks every password reset operation.
--
-- Supports:
-- • Email self-service reset
-- • Administrator reset
-- • Temporary passwords
-- • Mandatory password change
--
-- ResetBy is nullable so audit history remains even if the
-- administrator account is deleted.
-- ============================================================

CREATE TABLE PasswordResetHistory
(
    Id CHAR(36) PRIMARY KEY,
    UserId CHAR(36) NOT NULL,
    ResetBy CHAR(36) NULL,
    ResetMethod VARCHAR(50) NOT NULL,
    TemporaryPasswordIssued BOOLEAN NOT NULL DEFAULT FALSE,
    MustChangePassword BOOLEAN NOT NULL DEFAULT TRUE,
    ResetAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    Notes TEXT NULL,
    CONSTRAINT FK_Reset_User
        FOREIGN KEY(UserId)
        REFERENCES Users(Id)
        ON DELETE CASCADE,

    CONSTRAINT FK_Reset_Admin
        FOREIGN KEY(ResetBy)
        REFERENCES Users(Id)
        ON DELETE SET NULL
);

CREATE INDEX IX_PasswordReset_User
ON PasswordResetHistory(UserId);

CREATE INDEX IX_PasswordReset_ResetAt
ON PasswordResetHistory(ResetAt);

-- ============================================================
-- 3. RECURRING BOOKING MANAGEMENT
--
-- Stores recurring booking templates.
--
-- Individual bookings generated from these templates are stored
-- in the Bookings table.
-- ============================================================

CREATE TABLE RecurringBookings
(
    Id CHAR(36) PRIMARY KEY,
    UserId CHAR(36) NOT NULL,
    VenueId CHAR(36) NOT NULL,
    PurposeId INT NOT NULL,
    StatusId INT NOT NULL,
    StartDate DATE NOT NULL,
    EndDate DATE NOT NULL,
    StartTime TIME NOT NULL,
    EndTime TIME NOT NULL,
    Frequency VARCHAR(50) NOT NULL,
    DayOfWeek INT NULL,
    ApprovedBy CHAR(36) NULL,
    ApprovedAt DATETIME NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT CHK_Recurring_Time
        CHECK (EndTime > StartTime),
    CONSTRAINT FK_Recurring_User
        FOREIGN KEY(UserId)
        REFERENCES Users(Id),
    CONSTRAINT FK_Recurring_Venue
        FOREIGN KEY(VenueId)
        REFERENCES Venues(Id),
    CONSTRAINT FK_Recurring_Purpose
        FOREIGN KEY(PurposeId)
        REFERENCES BookingPurposes(Id),
    CONSTRAINT FK_Recurring_Status
        FOREIGN KEY(StatusId)
        REFERENCES BookingStatuses(Id),
    CONSTRAINT FK_Recurring_ApprovedBy
        FOREIGN KEY(ApprovedBy)
        REFERENCES Users(Id)
        ON DELETE SET NULL
);

CREATE INDEX IX_Recurring_User
ON RecurringBookings(UserId);
CREATE INDEX IX_Recurring_Venue
ON RecurringBookings(VenueId);
CREATE INDEX IX_Recurring_Status
ON RecurringBookings(StatusId);
CREATE INDEX IX_Recurring_Dates
ON RecurringBookings(StartDate, EndDate);

-- =============================================================
-- LINK BOOKINGS TO RECURRING BOOKING TEMPLATES
--
-- Adds relationship after both tables exist.
-- Existing bookings remain unaffected because the column is nullable.
-- ==============================================================

ALTER TABLE Bookings
ADD COLUMN RecurringBookingId CHAR(36) NULL;
ALTER TABLE Bookings
ADD CONSTRAINT FK_Booking_Recurring
FOREIGN KEY(RecurringBookingId)
REFERENCES RecurringBookings(Id)
ON DELETE SET NULL;
CREATE INDEX IX_Booking_Recurring
ON Bookings(RecurringBookingId);

-- ============================================================
-- 4. REPORTING VIEWS
--
-- Views simplify reporting queries.

-- ============================================================
-- VIEW 1:
-- Upcoming Approved Bookings
-- ============================================================

CREATE VIEW vw_UpcomingBookings AS
SELECT
b.BookingReference,
CONCAT(
u.FirstName,
' ',
u.LastName
) AS RequestedBy,
v.Name AS Venue,
bp.Name AS Purpose,
b.StartTime,
b.EndTime,
bs.Name AS Status
FROM Bookings b
INNER JOIN Users u
ON b.UserId = u.Id
INNER JOIN Venues v
ON b.VenueId = v.Id
INNER JOIN BookingPurposes bp
ON b.PurposeId = bp.Id
INNER JOIN BookingStatuses bs
ON b.StatusId = bs.Id
WHERE
b.StartTime >= CURRENT_TIMESTAMP
AND
bs.Name = 'Approved';

-- ============================================================
-- VIEW 2:
-- Venue Usage Summary
--
-- Shows how often rooms are booked.
-- ============================================================

CREATE VIEW vw_VenueUsageSummary AS
SELECT
v.Id AS VenueId,
v.Name AS Venue,
COUNT(b.Id) AS TotalBookings
FROM Venues v
LEFT JOIN Bookings b
ON v.Id = b.VenueId
GROUP BY
v.Id,
v.Name;

-- ============================================================
-- VIEW 3:
-- Maintenance Schedule
-- F
-- Helps administrators monitor maintenance.
-- ============================================================

CREATE VIEW vw_MaintenanceSchedule AS
SELECT
v.Name AS Venue,
b.StartTime,
b.EndTime,
b.StatusId
FROM Bookings b
INNER JOIN Venues v
ON b.VenueId = v.Id
INNER JOIN BookingPurposes bp
ON b.PurposeId = bp.Id
WHERE
bp.Name = 'Maintenance';

-- ============================================================
-- END OF PART 5
-- ============================================================

