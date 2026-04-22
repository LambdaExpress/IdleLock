using IdleLock.Core.Settings;

namespace IdleLock.App.Presentation;

internal sealed class MediaAppPickerViewModel
{
    private IReadOnlyList<MediaAppPickerApp> _apps = [];
    private HashSet<string> _selectedPackages = new(StringComparer.OrdinalIgnoreCase);
    private string _query = string.Empty;

    public MediaAppPickerUiState State { get; private set; } = MediaAppPickerUiState.Loading;

    public MediaAppPickerUiState Open(IEnumerable<string> selectedPackages)
    {
        _apps = [];
        _selectedPackages = NormalizePackageNames(selectedPackages).ToHashSet(StringComparer.OrdinalIgnoreCase);
        _query = string.Empty;
        State = MediaAppPickerUiState.Loading;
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

        State = CreateState(isLoading: false);
        return State;
    }

    public MediaAppPickerUiState UpdateQuery(string? query)
    {
        _query = query?.Trim() ?? string.Empty;
        State = CreateState(isLoading: false);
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

        State = CreateState(isLoading: false);
        return State;
    }

    public IReadOnlyList<string> SelectedPackages =>
        _selectedPackages.Order(StringComparer.OrdinalIgnoreCase).ToArray();

    private MediaAppPickerUiState CreateState(bool isLoading)
    {
        if (isLoading)
        {
            return MediaAppPickerUiState.Loading;
        }

        var visibleApps = string.IsNullOrWhiteSpace(_query)
            ? _apps
            : _apps
                .Where(app =>
                    app.Label.Contains(_query, StringComparison.CurrentCultureIgnoreCase) ||
                    app.PackageName.Contains(_query, StringComparison.OrdinalIgnoreCase))
                .ToArray();

        return new MediaAppPickerUiState(
            IsLoading: false,
            Query: _query,
            IsEmpty: _apps.Count == 0,
            HasNoResults: _apps.Count > 0 && visibleApps.Count == 0,
            visibleApps
                .Select(app => new MediaAppPickerItemUiState(
                    app.PackageName,
                    app.Label,
                    _selectedPackages.Contains(app.PackageName)))
                .ToArray());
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

internal sealed record MediaAppPickerApp(string PackageName, string Label);

internal sealed record MediaAppPickerItemUiState(
    string PackageName,
    string Label,
    bool IsSelected);

internal sealed record MediaAppPickerUiState(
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
