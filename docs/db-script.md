-- Create database (optional, comment out if you are using an existing schema)
CREATE DATABASE IF NOT EXISTS vbs01;
USE vbs01;

-- Drop tables in reverse order of dependencies to avoid foreign key constraint errors on re-runs
DROP TABLE IF EXISTS AuditLogs;
DROP TABLE IF EXISTS Bookings;
DROP TABLE IF EXISTS VenueFeatures;
DROP TABLE IF EXISTS Features;
DROP TABLE IF EXISTS Venues;
DROP TABLE IF EXISTS Users;

-- =========================================
-- EPIC 1: Authentication & Security
-- =========================================
CREATE TABLE Users (
    Id CHAR(36) PRIMARY KEY,
    Email VARCHAR(255) NOT NULL UNIQUE,
    PasswordHash VARCHAR(255) NOT NULL,
    FirstName VARCHAR(100) NOT NULL,
    LastName VARCHAR(100) NOT NULL,
    Role VARCHAR(50) NOT NULL DEFAULT 'Student',
    IsEmailVerified BOOLEAN NOT NULL DEFAULT FALSE,
    FailedLoginAttempts INT NOT NULL DEFAULT 0,
    LockoutEnd DATETIME NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- =========================================
-- EPIC 2: Venue Management
-- =========================================
CREATE TABLE Venues (
    Id CHAR(36) PRIMARY KEY,
    Name VARCHAR(150) NOT NULL,
    Location VARCHAR(255) NOT NULL,
    Capacity INT NOT NULL,
    Type VARCHAR(50) NOT NULL, -- e.g., 'Lecture Room', 'Hall'
    IsUnderMaintenance BOOLEAN NOT NULL DEFAULT FALSE,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Equipment and features that can be assigned to venues
CREATE TABLE Features (
    Id CHAR(36) PRIMARY KEY,
    Name VARCHAR(100) NOT NULL UNIQUE, -- e.g., 'Projector', 'Whiteboard'
    Description TEXT NULL
);

-- Many-to-Many junction table mapping Features to Venues
CREATE TABLE VenueFeatures (
    VenueId CHAR(36) NOT NULL,
    FeatureId CHAR(36) NOT NULL,
    PRIMARY KEY (VenueId, FeatureId),
    FOREIGN KEY (VenueId) REFERENCES Venues(Id) ON DELETE CASCADE,
    FOREIGN KEY (FeatureId) REFERENCES Features(Id) ON DELETE CASCADE
);

-- =========================================
-- EPIC 3 & 4: Booking System & Timetables
-- =========================================
CREATE TABLE Bookings (
    Id CHAR(36) PRIMARY KEY,
    UserId CHAR(36) NOT NULL,
    VenueId CHAR(36) NOT NULL,
    StartTime DATETIME NOT NULL,
    EndTime DATETIME NOT NULL,
    Status VARCHAR(50) NOT NULL DEFAULT 'Pending', -- 'Pending', 'Confirmed', 'Cancelled', 'Rejected'
    IsRecurring BOOLEAN NOT NULL DEFAULT FALSE,
    RecurringGroupId CHAR(36) NULL, -- To link recurring bookings together
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NULL ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
    FOREIGN KEY (VenueId) REFERENCES Venues(Id) ON DELETE CASCADE
);

-- Index to optimize querying overlapping bookings (US-017)
CREATE INDEX IX_Bookings_Venue_Time ON Bookings(VenueId, StartTime, EndTime);


-- =========================================
-- EPIC 7: Performance & Infrastructure
-- =========================================
-- Audit Logs for system events (US-031)
CREATE TABLE AuditLogs (
    Id CHAR(36) PRIMARY KEY,
    UserId CHAR(36) NULL,
    Action VARCHAR(255) NOT NULL,
    IpAddress VARCHAR(45) NULL,
    Details TEXT NULL,
    Timestamp DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE SET NULL
);