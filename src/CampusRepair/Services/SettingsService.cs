using CampusRepair.Data;
using CampusRepair.Models.Enums;
using CampusRepair.Services.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CampusRepair.Services;

public sealed class SettingsService(IDbContextFactory<RepairDbContext> factory, DatabaseInitializer database)
    : ISettingsService
{
    public string DatabaseFilePath => database.FilePath;

    public async Task<AppTheme> GetThemeAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.AppSettings.AsNoTracking().Where(x => x.Id == 1)
            .Select(x => x.Theme).SingleAsync(cancellationToken);
    }

    public async Task SetThemeAsync(AppTheme theme, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(theme))
            throw new ArgumentException("主题类型无效。", nameof(theme));
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var settings = await db.AppSettings.SingleAsync(x => x.Id == 1, cancellationToken);
        settings.Theme = theme;
        await db.SaveChangesAsync(cancellationToken);
    }
}
