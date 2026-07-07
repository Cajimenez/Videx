using Videx.Application.DTOs.Business;
using Videx.Domain.Common;

namespace Videx.Application.Interfaces.Services;

public interface IBusinessService
{
    Task<Result<BusinessDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Result<PagedResult<BusinessDto>>> GetAllAsync(int page, int pageSize, string? search, CancellationToken ct = default);
    Task<Result<PagedResult<BusinessDto>>> GetAllAdminAsync(int page, int pageSize, string? search, CancellationToken ct = default);
    Task<Result<BusinessDto>> GetByOwnerIdAsync(string ownerId, CancellationToken ct = default);
    Task<Result<BusinessDto>> CreateAsync(CreateBusinessDto dto, string ownerId, CancellationToken ct = default);
    Task<Result<BusinessDto>> UpdateAsync(Guid id, UpdateBusinessDto dto, string ownerId, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid id, string ownerId, CancellationToken ct = default);
    Task<Result<BusinessDto>> UpdateLogoAsync(Guid id, string logoUrl, string ownerId, CancellationToken ct = default);
}
