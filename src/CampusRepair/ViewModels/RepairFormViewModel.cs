using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using CampusRepair.Models;
using CampusRepair.Models.Enums;
using CampusRepair.Presentation;
using CampusRepair.Services.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CampusRepair.ViewModels;

/// <summary>
/// 报修表单（登记与编辑共用）。前端校验与后端规则保持一致，用于即时提示；
/// 后端校验仍是最终依据，保存时的异常同样会被捕获并反馈。
/// </summary>
public sealed partial class RepairFormViewModel : ObservableObject
{
    private static readonly Regex PhonePattern =
        new(@"^\+?[0-9][0-9 ()-]*[0-9]$", RegexOptions.Compiled);

    private readonly IRepairOrderService _orders;

    public RepairFormViewModel(IRepairOrderService orders) => _orders = orders;

    public ObservableCollection<RepairCategory> Categories { get; } = new();

    public IReadOnlyList<EnumOption<RepairPriority>> PriorityOptions => FormOptions.Priorities;

    [ObservableProperty]
    private string _reporterName = string.Empty;

    [ObservableProperty]
    private string _phone = string.Empty;

    [ObservableProperty]
    private string _location = string.Empty;

    [ObservableProperty]
    private string _description = string.Empty;

    [ObservableProperty]
    private RepairCategory? _selectedCategory;

    [ObservableProperty]
    private EnumOption<RepairPriority> _selectedPriority = FormOptions.Priorities[0];

    [ObservableProperty]
    private string? _reporterNameError;

    [ObservableProperty]
    private string? _phoneError;

    [ObservableProperty]
    private string? _locationError;

    [ObservableProperty]
    private string? _descriptionError;

    [ObservableProperty]
    private string? _categoryError;

    public bool HasErrors =>
        ReporterNameError is not null || PhoneError is not null || LocationError is not null
        || DescriptionError is not null || CategoryError is not null;

    public async Task LoadCategoriesAsync()
    {
        var categories = await _orders.GetCategoriesAsync();
        Categories.Clear();
        foreach (RepairCategory category in categories)
            Categories.Add(category);

        SelectedCategory ??= Categories.FirstOrDefault();
    }

    public void FillFrom(RepairOrder order)
    {
        ReporterName = order.ReporterName;
        Phone = order.Phone;
        Location = order.Location;
        Description = order.Description;
        SelectedCategory = Categories.FirstOrDefault(x => x.Id == order.CategoryId)
            ?? Categories.FirstOrDefault();
        SelectedPriority = FormOptions.Priorities.FirstOrDefault(x => x.Value == order.Priority)
            ?? FormOptions.Priorities[0];
        ClearErrors();
    }

    public void Reset()
    {
        ReporterName = string.Empty;
        Phone = string.Empty;
        Location = string.Empty;
        Description = string.Empty;
        SelectedCategory = Categories.FirstOrDefault();
        SelectedPriority = FormOptions.Priorities[0];
        ClearErrors();
    }

    public void ClearErrors()
    {
        ReporterNameError = null;
        PhoneError = null;
        LocationError = null;
        DescriptionError = null;
        CategoryError = null;
    }

    /// <summary>执行前端校验，通过时返回 true。</summary>
    public bool Validate()
    {
        ReporterNameError = RequiredError(ReporterName, 50, "报修人");
        LocationError = RequiredError(Location, 200, "报修地点");
        DescriptionError = RequiredError(Description, 2000, "问题描述");

        string phone = Phone.Trim();
        if (string.IsNullOrWhiteSpace(phone))
        {
            PhoneError = "联系电话不能为空。";
        }
        else if (phone.Length > 30)
        {
            PhoneError = "联系电话不能超过 30 个字符。";
        }
        else
        {
            int digits = phone.Count(c => c is >= '0' and <= '9');
            PhoneError = digits is < 7 or > 15 || !PhonePattern.IsMatch(phone)
                ? "请输入 7~15 位数字，可包含空格、括号或短横线。"
                : null;
        }

        CategoryError = SelectedCategory is null ? "请选择故障分类。" : null;
        OnPropertyChanged(nameof(HasErrors));
        return !HasErrors;
    }

    public RepairOrderInput BuildInput() => new(
        ReporterName.Trim(),
        Phone.Trim(),
        Location.Trim(),
        SelectedCategory!.Id,
        Description.Trim(),
        SelectedPriority.Value);

    private static string? RequiredError(string value, int max, string label)
    {
        string trimmed = value.Trim();
        if (trimmed.Length == 0)
            return $"{label}不能为空。";
        return trimmed.Length > max ? $"{label}不能超过 {max} 个字符。" : null;
    }

    partial void OnReporterNameErrorChanged(string? value) => OnPropertyChanged(nameof(HasErrors));

    partial void OnPhoneErrorChanged(string? value) => OnPropertyChanged(nameof(HasErrors));

    partial void OnLocationErrorChanged(string? value) => OnPropertyChanged(nameof(HasErrors));

    partial void OnDescriptionErrorChanged(string? value) => OnPropertyChanged(nameof(HasErrors));

    partial void OnCategoryErrorChanged(string? value) => OnPropertyChanged(nameof(HasErrors));
}
