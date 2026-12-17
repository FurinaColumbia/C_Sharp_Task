using CampusRepair.Models.Enums;

namespace CampusRepair.Services.Contracts;

public interface ISettingsService
{
    string DatabaseFilePath { get; }
    Task<AppTheme> GetThemeAsync(CancellationToken cancellationToken = default);
    Task SetThemeAsync(AppTheme theme, CancellationToken cancellationToken = default);
}
