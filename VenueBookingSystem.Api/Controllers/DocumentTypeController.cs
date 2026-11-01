using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VenueBookingSystem.Application.Common.Models;
using VenueBookingSystem.Application.Interfaces;
using VenueBookingSystem.Application.Security;

namespace VenueBookingSystem.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DocumentTypeController : ControllerBase
    {
        private readonly IDocumentTypeService _documentTypeService;
        private readonly IAuditLogService _auditLogService;

        public DocumentTypeController(IDocumentTypeService documentTypeService, IAuditLogService auditLogService)
        {
            _documentTypeService = documentTypeService;
            _auditLogService = auditLogService;
        }

        [HttpGet]
        public async Task<IActionResult> GetDocumentTypes()
        {
            var types = await _documentTypeService.GetAllDocumentTypesAsync();
            return Ok(types);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetDocumentTypeById(Guid id)
        {
            var type = await _documentTypeService.GetDocumentTypeByIdAsync(id);
            if (type == null) return NotFound(new { message = "Document type not found." });
            return Ok(type);
        }

        [Authorize(Policy = AppPermissions.DocumentTypes.Manage)]
        [HttpPost]
        public async Task<IActionResult> CreateDocumentType([FromBody] CreateDocumentTypeRequest request)
        {
            try
            {
                var docType = await _documentTypeService.CreateDocumentTypeAsync(request);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(null, "Document Type Created", ip, $"Created document type '{docType.Name}'");
                return Ok(docType);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Policy = AppPermissions.DocumentTypes.Manage)]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDocumentType(Guid id, [FromBody] UpdateDocumentTypeRequest request)
        {
            try
            {
                var docType = await _documentTypeService.UpdateDocumentTypeAsync(id, request);
                var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _auditLogService.LogAsync(null, "Document Type Updated", ip, $"Updated document type '{docType.Name}'");
                return Ok(docType);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Policy = AppPermissions.DocumentTypes.Manage)]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDocumentType(Guid id)
        {
            var success = await _documentTypeService.DeleteDocumentTypeAsync(id);
            if (!success) return NotFound(new { message = "Document type not found." });

            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            await _auditLogService.LogAsync(null, "Document Type Deleted", ip, $"Deleted document type {id}");

            return Ok(new { message = "Document type deleted successfully." });
        }
    }
}
