using System.Collections.ObjectModel;
using IdleLock.Core.Settings;

namespace IdleLock.App.Presentation;

public sealed class MediaAppPickerViewModel : ObservableObject
{
    private IReadOnlyList<MediaAppPickerApp> _apps = [];
    private HashSet<string> _selectedPackages = new(StringComparer.OrdinalIgnoreCase);
    private string _query = string.Empty;
    private bool _isLoading = true;
    private bool _isEmpty;
    private bool _hasNoResults;

    public MediaAppPickerViewModel()
    {
        ToggleSelectionCommand = new RelayCommand<string>(packageName =>
        {
            if (!string.IsNullOrWhiteSpace(packageName))
            {
                ToggleSelection(packageName);
            }
        });
        ConfirmSelectionCommand = new RelayCommand(() =>
            SelectionConfirmed?.Invoke(this, SelectedPackages));
    }

    public event EventHandler<IReadOnlyList<string>>? SelectionConfirmed;

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public string Query
    {
        get => _query;
        set
        {
            if (SetProperty(ref _query, value?.Trim() ?? string.Empty))
            {
                RefreshItems(isLoading: false);
            }
        }
    }

    public bool IsEmpty
    {
        get => _isEmpty;
        private set => SetProperty(ref _isEmpty, value);
    }

    public bool HasNoResults
    {
        get => _hasNoResults;
        private set => SetProperty(ref _hasNoResults, value);
    }

    public ObservableCollection<MediaAppPickerItemUiState> Items { get; } = [];

    public RelayCommand<string> ToggleSelectionCommand { get; }

    public RelayCommand ConfirmSelectionCommand { get; }

    public IReadOnlyList<string> SelectedPackages =>
        _selectedPackages.Order(StringComparer.OrdinalIgnoreCase).ToArray();

    public MediaAppPickerUiState State => new(
        IsLoading,
        Query,
        IsEmpty,
        HasNoResults,
        Items.ToArray());

    public MediaAppPickerUiState Open(IEnumerable<string> selectedPackages)
    {
        _apps = [];
        _selectedPackages = NormalizePackageNames(selectedPackages).ToHashSet(StringComparer.OrdinalIgnoreCase);
        _query = string.Empty;
        OnPropertyChanged(nameof(Query));
        RefreshItems(isLoading: true);
        return State;
    }

    public MediaAppPickerUiState LoadApps(IEnumerable<MediaAppPickerApp> apps)
    {
        _apps = apps
            .Where(app => !string.IsNullOrWhiteSpace(app.PackageName) && !string.IsNullOrWhiteSpace(app.Label))
            .Select(app => app with { PackageName = PackageListParser.NormalizePackageName(app.PackageName) })
            .DistinctBy(app => app.PackageName, StringComparer.OrdinalIgnoreCase)
            .OrderBy(app => app.Label, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(app => app.PackageName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        RefreshItems(isLoading: false);
        return State;
    }

    public MediaAppPickerUiState ToggleSelection(string packageName)
    {
        var normalizedPackageName = PackageListParser.NormalizePackageName(packageName);
        if (normalizedPackageName.Length == 0)
        {
            return State;
        }

        if (!_selectedPackages.Add(normalizedPackageName))
        {
            _selectedPackages.Remove(normalizedPackageName);
        }

        RefreshItems(isLoading: false);
        return State;
    }

    private void RefreshItems(bool isLoading)
    {
        IsLoading = isLoading;
        if (isLoading)
        {
            IsEmpty = false;
            HasNoResults = false;
            ReplaceAll(Items, Array.Empty<MediaAppPickerItemUiState>());
            return;
        }

        var visibleApps = string.IsNullOrWhiteSpace(Query)
            ? _apps
            : _apps
                .Where(app =>
                    app.Label.Contains(Query, StringComparison.CurrentCultureIgnoreCase) ||
                    app.PackageName.Contains(Query, StringComparison.OrdinalIgnoreCase))
                .ToArray();

        IsEmpty = _apps.Count == 0;
        HasNoResults = _apps.Count > 0 && visibleApps.Count == 0;
        ReplaceAll(
            Items,
            visibleApps.Select(app => new MediaAppPickerItemUiState(
                app.PackageName,
                app.Label,
                app.IconPng,
                _selectedPackages.Contains(app.PackageName))));
    }

    private static IReadOnlyList<string> NormalizePackageNames(IEnumerable<string> packageNames)
    {
        return packageNames
            .Select(PackageListParser.NormalizePackageName)
            .Where(packageName => packageName.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}

public sealed record MediaAppPickerApp(string PackageName, string Label, byte[]? IconPng = null);

public sealed record MediaAppPickerItemUiState(
    string PackageName,
    string Label,
    byte[]? IconPng,
    bool IsSelected);

public sealed record MediaAppPickerUiState(
    bool IsLoading,
    string Query,
    bool IsEmpty,
    bool HasNoResults,
    IReadOnlyList<MediaAppPickerItemUiState> Items)
{
    public static MediaAppPickerUiState Loading { get; } = new(
        IsLoading: true,
        Query: string.Empty,
        IsEmpty: false,
        HasNoResults: false,
        Items: []);
}
