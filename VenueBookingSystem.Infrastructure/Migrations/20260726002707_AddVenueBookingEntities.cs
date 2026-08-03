using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VenueBookingSystem.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVenueBookingEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                SET @audit_exists := (
                    SELECT COUNT(*)
                    FROM information_schema.tables
                    WHERE table_schema = DATABASE()
                      AND table_name = 'AuditLogs'
                );

                SET @audit_sql := IF(
                    @audit_exists = 0,
                    'CREATE TABLE `AuditLogs` (
                        `Id` char(36) NOT NULL,
                        `UserId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
                        `Action` varchar(255) NOT NULL,
                        `EntityName` varchar(100) NULL,
                        `EntityId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
                        `IpAddress` varchar(45) NULL,
                        `Details` text NULL,
                        `CreatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
                        PRIMARY KEY (`Id`),
                        KEY `IX_AuditLogs_UserId` (`UserId`),
                        CONSTRAINT `FK_AuditLogs_Users_UserId`
                            FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`)
                            ON DELETE SET NULL
                    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;',
                    'ALTER TABLE `AuditLogs`
                        MODIFY COLUMN `Action` varchar(255) NOT NULL,
                        ADD COLUMN IF NOT EXISTS `EntityName` varchar(100) NULL AFTER `Action`,
                        ADD COLUMN IF NOT EXISTS `EntityId` char(36) NULL AFTER `EntityName`,
                        MODIFY COLUMN `IpAddress` varchar(45) NULL,
                        MODIFY COLUMN `Details` text NULL,
                        CHANGE COLUMN `Timestamp` `CreatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6);'
                );

                PREPARE stmt FROM @audit_sql;
                EXECUTE stmt;
                DEALLOCATE PREPARE stmt;

                CREATE TABLE IF NOT EXISTS `Features` (
                    `Id` char(36) NOT NULL,
                    `Name` varchar(100) NOT NULL,
                    `Description` varchar(255) NOT NULL,
                    PRIMARY KEY (`Id`)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

                CREATE TABLE IF NOT EXISTS `Venues` (
                    `Id` char(36) NOT NULL,
                    `Name` varchar(150) NOT NULL,
                    `Code` varchar(50) NOT NULL,
                    `Location` varchar(150) NOT NULL,
                    `Capacity` int NOT NULL,
                    `Type` varchar(50) NOT NULL,
                    `IsUnderMaintenance` tinyint(1) NOT NULL,
                    `CreatedAt` datetime(6) NOT NULL,
                    `UpdatedAt` datetime(6) NULL,
                    PRIMARY KEY (`Id`)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

                CREATE TABLE IF NOT EXISTS `Bookings` (
                    `Id` char(36) NOT NULL,
                    `UserId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
                    `VenueId` char(36) NOT NULL,
                    `StartTime` datetime(6) NOT NULL,
                    `EndTime` datetime(6) NOT NULL,
                    `Purpose` varchar(255) NOT NULL,
                    `Status` varchar(50) NOT NULL,
                    `RequiredFeatures` longtext NOT NULL,
                    `IsRecurring` tinyint(1) NOT NULL,
                    `RecurringGroupId` longtext NULL,
                    `IsReminderSent` tinyint(1) NOT NULL DEFAULT 0,
                    `CreatedAt` datetime(6) NOT NULL,
                    `UpdatedAt` datetime(6) NULL,
                    PRIMARY KEY (`Id`),
                    KEY `IX_Bookings_UserId` (`UserId`),
                    KEY `IX_Bookings_VenueId` (`VenueId`),
                    CONSTRAINT `FK_Bookings_Users_UserId`
                        FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`)
                        ON DELETE RESTRICT,
                    CONSTRAINT `FK_Bookings_Venues_VenueId`
                        FOREIGN KEY (`VenueId`) REFERENCES `Venues` (`Id`)
                        ON DELETE CASCADE
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

                CREATE TABLE IF NOT EXISTS `TimetableEntries` (
                    `Id` char(36) NOT NULL,
                    `VenueId` char(36) NOT NULL,
                    `DayOfWeek` int NOT NULL,
                    `StartTime` time(6) NOT NULL,
                    `EndTime` time(6) NOT NULL,
                    `CourseCode` varchar(50) NOT NULL,
                    `Description` longtext NOT NULL,
                    `LecturerName` varchar(100) NOT NULL,
                    `CreatedAt` datetime(6) NOT NULL,
                    PRIMARY KEY (`Id`),
                    KEY `IX_TimetableEntries_VenueId` (`VenueId`),
                    CONSTRAINT `FK_TimetableEntries_Venues_VenueId`
                        FOREIGN KEY (`VenueId`) REFERENCES `Venues` (`Id`)
                        ON DELETE CASCADE
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

                CREATE TABLE IF NOT EXISTS `VenueFeatures` (
                    `VenueId` char(36) NOT NULL,
                    `FeatureId` char(36) NOT NULL,
                    PRIMARY KEY (`VenueId`, `FeatureId`),
                    KEY `IX_VenueFeatures_FeatureId` (`FeatureId`),
                    CONSTRAINT `FK_VenueFeatures_Features_FeatureId`
                        FOREIGN KEY (`FeatureId`) REFERENCES `Features` (`Id`)
                        ON DELETE CASCADE,
                    CONSTRAINT `FK_VenueFeatures_Venues_VenueId`
                        FOREIGN KEY (`VenueId`) REFERENCES `Venues` (`Id`)
                        ON DELETE CASCADE
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                SET @audit_exists := (
                    SELECT COUNT(*)
                    FROM information_schema.tables
                    WHERE table_schema = DATABASE()
                      AND table_name = 'AuditLogs'
                );

                SET @audit_sql := IF(
                    @audit_exists = 0,
                    'SELECT 1;',
                    'ALTER TABLE `AuditLogs`
                        MODIFY COLUMN `Action` varchar(100) NOT NULL,
                        DROP COLUMN `EntityName`,
                        DROP COLUMN `EntityId`,
                        MODIFY COLUMN `IpAddress` varchar(50) NOT NULL,
                        MODIFY COLUMN `Details` longtext NOT NULL,
                        CHANGE COLUMN `CreatedAt` `Timestamp` datetime(6) NOT NULL;'
                );

                PREPARE stmt FROM @audit_sql;
                EXECUTE stmt;
                DEALLOCATE PREPARE stmt;

                DROP TABLE IF EXISTS `VenueFeatures`;
                DROP TABLE IF EXISTS `TimetableEntries`;
                DROP TABLE IF EXISTS `Bookings`;
                DROP TABLE IF EXISTS `Features`;
                DROP TABLE IF EXISTS `Venues`;
            ");
        }
    }
}