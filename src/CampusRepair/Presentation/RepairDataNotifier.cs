namespace CampusRepair.Presentation;

/// <summary>
/// 报修数据变更通知。任何新增、编辑、删除、状态更新或演示数据生成后发出，
/// 订阅的页面据此重新查询，避免各页面显示过期数据。
/// </summary>
public interface IRepairDataNotifier
{
    event EventHandler? DataChanged;

    void NotifyDataChanged();
}

public sealed class RepairDataNotifier : IRepairDataNotifier
{
    public event EventHandler? DataChanged;

    public void NotifyDataChanged() => DataChanged?.Invoke(this, EventArgs.Empty);
}
