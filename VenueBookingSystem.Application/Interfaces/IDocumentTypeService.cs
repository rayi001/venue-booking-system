using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VenueBookingSystem.Application.Common.Models;

namespace VenueBookingSystem.Application.Interfaces
{
    public interface IDocumentTypeService
    {
        Task<List<DocumentTypeDto>> GetAllDocumentTypesAsync();
        Task<DocumentTypeDto?> GetDocumentTypeByIdAsync(Guid id);
        Task<DocumentTypeDto> CreateDocumentTypeAsync(CreateDocumentTypeRequest request);
        Task<DocumentTypeDto> UpdateDocumentTypeAsync(Guid id, UpdateDocumentTypeRequest request);
        Task<bool> DeleteDocumentTypeAsync(Guid id);
    }
}
