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
    public class DocumentTypeService : IDocumentTypeService
    {
        private readonly ApplicationDbContext _context;

        public DocumentTypeService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<DocumentTypeDto>> GetAllDocumentTypesAsync()
        {
            var types = await _context.DocumentTypes
                .OrderBy(d => d.Name)
                .ToListAsync();

            return types.Select(d => new DocumentTypeDto
            {
                Id = d.Id,
                Name = d.Name,
                Description = d.Description,
                IsActive = d.IsActive
            }).ToList();
        }

        public async Task<DocumentTypeDto?> GetDocumentTypeByIdAsync(Guid id)
        {
            var d = await _context.DocumentTypes.FindAsync(id);
            if (d == null) return null;

            return new DocumentTypeDto
            {
                Id = d.Id,
                Name = d.Name,
                Description = d.Description,
                IsActive = d.IsActive
            };
        }

        public async Task<DocumentTypeDto> CreateDocumentTypeAsync(CreateDocumentTypeRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new Exception("Document type name is required.");
            }

            var docType = new DocumentType
            {
                Id = Guid.NewGuid(),
                Name = request.Name.Trim(),
                Description = request.Description.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _context.DocumentTypes.AddAsync(docType);
            await _context.SaveChangesAsync();

            return new DocumentTypeDto
            {
                Id = docType.Id,
                Name = docType.Name,
                Description = docType.Description,
                IsActive = docType.IsActive
            };
        }

        public async Task<DocumentTypeDto> UpdateDocumentTypeAsync(Guid id, UpdateDocumentTypeRequest request)
        {
            var d = await _context.DocumentTypes.FindAsync(id);
            if (d == null)
            {
                throw new Exception("Document type not found.");
            }

            d.Name = request.Name.Trim();
            d.Description = request.Description.Trim();
            d.IsActive = request.IsActive;

            await _context.SaveChangesAsync();

            return new DocumentTypeDto
            {
                Id = d.Id,
                Name = d.Name,
                Description = d.Description,
                IsActive = d.IsActive
            };
        }

        public async Task<bool> DeleteDocumentTypeAsync(Guid id)
        {
            var d = await _context.DocumentTypes.FindAsync(id);
            if (d == null) return false;

            _context.DocumentTypes.Remove(d);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
