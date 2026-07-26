using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VenueBookingSystem.Domain.Entities;

namespace VenueBookingSystem.Infrastructure.Data.Seed
{
    public static class VenueSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
            // Seed Document Types
            if (!await context.DocumentTypes.AnyAsync())
            {
                var docTypes = new List<DocumentType>
                {
                    new DocumentType { Id = Guid.NewGuid(), Name = "Academic Lecture", Description = "Regular course lectures and teaching sessions" },
                    new DocumentType { Id = Guid.NewGuid(), Name = "Lab Session", Description = "Practical computer lab or science lab sessions" },
                    new DocumentType { Id = Guid.NewGuid(), Name = "Exam / Test", Description = "Course examinations, quizzes, and assessments" },
                    new DocumentType { Id = Guid.NewGuid(), Name = "Conference / Workshop", Description = "Academic conferences and interactive workshops" },
                    new DocumentType { Id = Guid.NewGuid(), Name = "Seminar / Presentation", Description = "Guest lectures, research seminars, and student presentations" },
                    new DocumentType { Id = Guid.NewGuid(), Name = "Meeting / Discussion", Description = "Departmental, staff, or committee meetings" },
                    new DocumentType { Id = Guid.NewGuid(), Name = "Special Academic Event", Description = "Graduation ceremonies, open days, and university events" },
                    new DocumentType { Id = Guid.NewGuid(), Name = "Other", Description = "Other custom document or request type" }
                };
                await context.DocumentTypes.AddRangeAsync(docTypes);
                await context.SaveChangesAsync();
            }

            if (await context.Venues.AnyAsync())
            {
                return;
            }

            // Seed Features
            List<Feature> features;
            if (!await context.Features.AnyAsync())
            {
                features = new List<Feature>
                {
                    new Feature { Id = Guid.Parse("f1111111-1111-1111-1111-111111111111"), Name = "Projector", Description = "HD multimedia projector" },
                    new Feature { Id = Guid.Parse("f2222222-2222-2222-2222-222222222222"), Name = "Whiteboard", Description = "Large magnetic whiteboard" },
                    new Feature { Id = Guid.Parse("f3333333-3333-3333-3333-333333333333"), Name = "Air Conditioning", Description = "Climate controlled" },
                    new Feature { Id = Guid.Parse("f4444444-4444-4444-4444-444444444444"), Name = "Sound System", Description = "Built-in speakers" },
                    new Feature { Id = Guid.Parse("f5555555-5555-5555-5555-555555555555"), Name = "WiFi", Description = "High-speed wireless internet" },
                    new Feature { Id = Guid.Parse("f6666666-6666-6666-6666-666666666666"), Name = "Video Conferencing", Description = "Zoom/Teams equipment" },
                    new Feature { Id = Guid.Parse("f7777777-7777-7777-7777-777777777777"), Name = "Smart Board", Description = "Interactive display" },
                    new Feature { Id = Guid.Parse("f8888888-8888-8888-8888-888888888888"), Name = "Microphones", Description = "Wireless microphones" },
                    new Feature { Id = Guid.Parse("f9999999-9999-9999-9999-999999999999"), Name = "Computers", Description = "Desktop computers" },
                    new Feature { Id = Guid.Parse("faaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), Name = "Wheelchair Access", Description = "Accessibility support" }
                };

                await context.Features.AddRangeAsync(features);
                await context.SaveChangesAsync();
            }
            else
            {
                features = await context.Features.ToListAsync();
            }

            // Seed Rooms
            var venues = new List<Venue>
            {
                new Venue { Id = Guid.Parse("e1111111-1111-1111-1111-111111111111"), Name = "Lecture Room A101", Code = "A101", Location = "Building A", Capacity = 40, Type = "Lecture Room", IsUnderMaintenance = false },
                new Venue { Id = Guid.Parse("e2222222-2222-2222-2222-222222222222"), Name = "Lecture Room A102", Code = "A102", Location = "Building A", Capacity = 45, Type = "Lecture Room", IsUnderMaintenance = false },
                new Venue { Id = Guid.Parse("e3333333-3333-3333-3333-333333333333"), Name = "Computer Lab B201", Code = "B201", Location = "Building B", Capacity = 35, Type = "Computer Lab", IsUnderMaintenance = false },
                new Venue { Id = Guid.Parse("e4444444-4444-4444-4444-444444444444"), Name = "Conference Room C101", Code = "C101", Location = "Building C", Capacity = 20, Type = "Conference Room", IsUnderMaintenance = false },
                new Venue { Id = Guid.Parse("e5555555-5555-5555-5555-555555555555"), Name = "Main Hall", Code = "HALL1", Location = "Building D", Capacity = 300, Type = "Hall", IsUnderMaintenance = false },
                new Venue { Id = Guid.Parse("e6666666-6666-6666-6666-666666666666"), Name = "Seminar Room S1", Code = "S1", Location = "Building E", Capacity = 60, Type = "Seminar Room", IsUnderMaintenance = false },
                new Venue { Id = Guid.Parse("e7777777-7777-7777-7777-777777777777"), Name = "Seminar Room S2", Code = "S2", Location = "Building E", Capacity = 60, Type = "Seminar Room", IsUnderMaintenance = true },
                new Venue { Id = Guid.Parse("e8888888-8888-8888-8888-888888888888"), Name = "Auditorium", Code = "AUD1", Location = "Building F", Capacity = 500, Type = "Auditorium", IsUnderMaintenance = false },
                new Venue { Id = Guid.Parse("e9999999-9999-9999-9999-999999999999"), Name = "Meeting Room M1", Code = "M1", Location = "Building G", Capacity = 15, Type = "Meeting Room", IsUnderMaintenance = false },
                new Venue { Id = Guid.Parse("eaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), Name = "Sports Hall", Code = "SPORT1", Location = "Sports Complex", Capacity = 200, Type = "Sports Hall", IsUnderMaintenance = false }
            };

            await context.Venues.AddRangeAsync(venues);
            await context.SaveChangesAsync();

            // Link Venue Features
            var venueFeatures = new List<VenueFeature>
            {
                // A101
                new VenueFeature { VenueId = venues[0].Id, FeatureId = features[0].Id },
                new VenueFeature { VenueId = venues[0].Id, FeatureId = features[1].Id },
                new VenueFeature { VenueId = venues[0].Id, FeatureId = features[2].Id },
                new VenueFeature { VenueId = venues[0].Id, FeatureId = features[4].Id },
                // A102
                new VenueFeature { VenueId = venues[1].Id, FeatureId = features[0].Id },
                new VenueFeature { VenueId = venues[1].Id, FeatureId = features[1].Id },
                new VenueFeature { VenueId = venues[1].Id, FeatureId = features[2].Id },
                new VenueFeature { VenueId = venues[1].Id, FeatureId = features[4].Id },
                // B201
                new VenueFeature { VenueId = venues[2].Id, FeatureId = features[0].Id },
                new VenueFeature { VenueId = venues[2].Id, FeatureId = features[2].Id },
                new VenueFeature { VenueId = venues[2].Id, FeatureId = features[4].Id },
                new VenueFeature { VenueId = venues[2].Id, FeatureId = features[8].Id },
                // C101
                new VenueFeature { VenueId = venues[3].Id, FeatureId = features[0].Id },
                new VenueFeature { VenueId = venues[3].Id, FeatureId = features[3].Id },
                new VenueFeature { VenueId = venues[3].Id, FeatureId = features[4].Id },
                new VenueFeature { VenueId = venues[3].Id, FeatureId = features[5].Id }
            };

            await context.VenueFeatures.AddRangeAsync(venueFeatures);
            await context.SaveChangesAsync();
        }
    }
}
