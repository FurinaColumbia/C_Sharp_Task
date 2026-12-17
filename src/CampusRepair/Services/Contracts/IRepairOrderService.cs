using CampusRepair.Models;
using CampusRepair.Models.Enums;

namespace CampusRepair.Services.Contracts;

public interface IRepairOrderService
{
    Task<IReadOnlyList<RepairOrder>> SearchAsync(RepairQuery query, CancellationToken cancellationToken = default);
    Task<RepairOrder?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RepairCategory>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<RepairOrder> CreateAsync(RepairOrderInput input, CancellationToken cancellationToken = default);
    Task<RepairOrder> UpdateAsync(int id, RepairOrderInput input, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<RepairOrder> ChangeStatusAsync(int id, RepairStatus newStatus, string? remark = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RepairStatusHistory>> GetHistoryAsync(int id, CancellationToken cancellationToken = default);
}
