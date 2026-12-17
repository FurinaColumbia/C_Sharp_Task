using System.IO;
using CampusRepair.Models.Enums;
using CampusRepair.Presentation;
using CampusRepair.Services.Contracts;
using CampusRepair.ViewModels;
using Xunit;

namespace CampusRepair.Tests;

public sealed class RepairViewModelTests
{
    [Fact]
    public async Task RegistrationRejectsIncompleteFormAndResetsAfterSaving()
    {
        using var database = new BackendTests.TestDatabase();
        var orders = database.Get<IRepairOrderService>();
        var notifications = new Notifications();
        var notifier = new RepairDataNotifier();
        int changes = 0;
        notifier.DataChanged += (_, _) => changes++;
        var page = new RepairCreateViewModel(orders, notifications, notifier);
        await page.RefreshAsync();

        await page.SubmitCommand.ExecuteAsync(null);
        Assert.True(page.Form.HasErrors);
        Assert.True(notifications.Failed);
        Assert.Equal(0, changes);

        page.Form.ReporterName = "界面测试人员";
        page.Form.Phone = "123";
        page.Form.Location = "测试楼";
        page.Form.Description = "测试报修";
        await page.SubmitCommand.ExecuteAsync(null);
        Assert.NotNull(page.Form.PhoneError);
        Assert.Empty(await orders.SearchAsync(new(), TestContext.Current.CancellationToken));

        page.Form.Phone = "00000000000";
        await page.SubmitCommand.ExecuteAsync(null);
        Assert.True(notifications.Succeeded);
        Assert.Equal(1, changes);
        Assert.False(page.Form.HasErrors);
        Assert.Empty(page.Form.ReporterName);
        var saved = Assert.Single(await orders.SearchAsync(new(), TestContext.Current.CancellationToken));
        Assert.Equal("界面测试人员", saved.ReporterName);
    }

    [Fact]
    public async Task EditAndDetailCommandsSaveChangesAndAdvanceHistory()
    {
        using var database = new BackendTests.TestDatabase();
        var orders = database.Get<IRepairOrderService>();
        var token = TestContext.Current.CancellationToken;
        var order = await orders.CreateAsync(CreateInput("界面测试人员"), token);
        var edit = new RepairEditViewModel(orders, new RepairFormViewModel(orders));
        bool? saved = null;
        edit.CloseRequested += (_, result) => saved = result;
        await edit.LoadAsync(order.Id);
        Assert.Equal(order.Number, edit.Number);
        edit.Form.Location = "已编辑";
        edit.CancelCommand.Execute(null);
        Assert.False(saved);
        Assert.Equal(order.Location, (await orders.GetByIdAsync(order.Id, token))?.Location);

        await edit.SaveCommand.ExecuteAsync(null);
        Assert.True(saved);

        var notifier = new RepairDataNotifier();
        int changes = 0;
        notifier.DataChanged += (_, _) => changes++;
        var detail = new RepairDetailViewModel(orders, notifier);
        detail.CloseRequested += (_, result) => saved = result;
        await detail.LoadAsync(order.Id);
        Assert.Equal("已编辑", detail.Order?.Location);
        detail.Remark = "开始处理";
        await detail.AdvanceStatusCommand.ExecuteAsync(null);
        Assert.Equal(RepairStatus.InProgress, detail.Order?.Status);
        Assert.Contains(detail.History, entry => entry.Remark == "开始处理");
        Assert.Empty(detail.Remark);
        await detail.AdvanceStatusCommand.ExecuteAsync(null);
        await detail.AdvanceStatusCommand.ExecuteAsync(null);
        Assert.Equal(RepairStatus.Completed, detail.Order?.Status);
        Assert.Equal(3, detail.History.Count);
        Assert.False(detail.CanAdvance);
        Assert.Equal(2, changes);
        detail.CloseCommand.Execute(null);
        Assert.False(saved);
    }

    [Fact]
    public async Task ListCommandsUseCurrentFiltersForExportAndRequireDeletionConfirmation()
    {
        using var database = new BackendTests.TestDatabase();
        var orders = database.Get<IRepairOrderService>();
        var token = TestContext.Current.CancellationToken;
        var target = await orders.CreateAsync(CreateInput("目标报修人"), token);
        var other = await orders.CreateAsync(CreateInput("其他报修人"), token);
        var dialogs = new Dialogs();
        var notifications = new Notifications();
        var notifier = new RepairDataNotifier();
        int changes = 0;
        notifier.DataChanged += (_, _) => changes++;
        string path = Path.Combine(Path.GetDirectoryName(database.FilePath)!, "export.csv");
        var fileDialog = new SaveDialog();
        var page = new RepairListViewModel(orders, database.Get<ICsvExportService>(),
            dialogs, fileDialog, notifications, notifier);
        await page.RefreshAsync();
        page.Keyword = "  目标  ";
        page.SelectedStatusFilter = page.StatusFilters.Single(option => option.Value == RepairStatus.Pending);
        await page.SearchCommand.ExecuteAsync(null);
        Assert.Equal(target.Id, Assert.Single(page.Orders).Id);
        Assert.Equal(1, page.ResultCount);

        await page.ExportCommand.ExecuteAsync(null);
        Assert.False(File.Exists(path));
        fileDialog.Path = path;
        await page.ExportCommand.ExecuteAsync(null);
        string csv = await File.ReadAllTextAsync(path, token);
        Assert.Contains(target.Number, csv);
        Assert.DoesNotContain(other.Number, csv);
        Assert.True(notifications.Succeeded);

        page.SelectedOrder = Assert.Single(page.Orders);
        await page.ViewDetailCommand.ExecuteAsync(null);
        Assert.Equal(target.Id, dialogs.DetailId);
        await page.DeleteCommand.ExecuteAsync(null);
        Assert.True(dialogs.Destructive);
        Assert.NotNull(await orders.GetByIdAsync(target.Id, token));
        Assert.Equal(0, changes);
        dialogs.Confirmed = true;
        await page.DeleteCommand.ExecuteAsync(null);
        await page.ResetFiltersCommand.ExecuteAsync(null);
        Assert.Equal(other.Id, Assert.Single(page.Orders).Id);
        Assert.Null(await orders.GetByIdAsync(target.Id, token));
        Assert.Equal(1, changes);
        Assert.False(notifications.Failed);
    }

    private static RepairOrderInput CreateInput(string name) =>
        new(name, "00000000000", "测试楼", 1, "测试报修", RepairPriority.Normal);

    private sealed class Notifications : INotificationService
    {
        public bool Succeeded { get; private set; }
        public bool Failed { get; private set; }

        public void Success(string message, string? title = null) => Succeeded = true;
        public void Error(string message, string? title = null) => Failed = true;
        public void Info(string message, string? title = null) { }
    }

    private sealed class SaveDialog : IFileDialogService
    {
        public string? Path { get; set; }
        public string? AskSavePath(string suggestedFileName, string filter) => Path;
    }

    private sealed class Dialogs : IDialogService
    {
        public int? DetailId { get; private set; }
        public bool Confirmed { get; set; }
        public bool Destructive { get; private set; }

        public Task<bool> ConfirmAsync(string title, string message, string confirmText, string cancelText, bool destructive)
        {
            Destructive = destructive;
            return Task.FromResult(Confirmed);
        }

        public Task<bool> ShowRepairDetailAsync(int orderId)
        {
            DetailId = orderId;
            return Task.FromResult(false);
        }

        public Task AlertAsync(string title, string message, string closeText) => Task.CompletedTask;
        public Task<bool> ShowRepairEditAsync(int orderId) => Task.FromResult(false);
    }
}
