using CampusRepair.Models;
using CampusRepair.Presentation;
using CampusRepair.Services.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CampusRepair.ViewModels;

/// <summary>报修编辑对话框：只修改用户可编辑字段，不改变编号、创建时间与状态。</summary>
public sealed partial class RepairEditViewModel : ObservableObject, IDialogViewModel
{
    private readonly IRepairOrderService _orders;
    private int _orderId;

    public RepairEditViewModel(IRepairOrderService orders, RepairFormViewModel form)
    {
        _orders = orders;
        Form = form;
    }

    public event EventHandler<bool>? CloseRequested;

    public RepairFormViewModel Form { get; }

    public string Number { get; private set; } = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public async Task LoadAsync(int orderId)
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await Form.LoadCategoriesAsync();
            RepairOrder? order = await _orders.GetByIdAsync(orderId);
            if (order is null)
            {
                ErrorMessage = "该报修单不存在或已被删除。";
                return;
            }

            _orderId = order.Id;
            Number = order.Number;
            OnPropertyChanged(nameof(Number));
            Form.FillFrom(order);
        }
        catch (Exception ex)
        {
            ErrorMessage = ErrorText.Describe(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsBusy)
            return;

        if (!Form.Validate())
            return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await _orders.UpdateAsync(_orderId, Form.BuildInput());
            CloseRequested?.Invoke(this, true);
        }
        catch (Exception ex)
        {
            ErrorMessage = ErrorText.Describe(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, false);

    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasError));
}
