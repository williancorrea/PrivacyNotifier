using System.Windows.Input;
using CamMicIndicator.Core.Apps;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CamMicIndicator.Core.IgnoredApps;

/// <summary>
/// The "Apps ignorados" (ignored apps) section of the settings window (RF12, ATV-21): the list, the removal of an app and
/// two ways to add one, from the apps seen in this session or by choosing its <c>.exe</c>. The window only binds to it.
/// </summary>
/// <remarks>
/// Not thread-safe: every member must be called on the UI thread. A change made elsewhere (the panel of the floating
/// icon) raises <see cref="ISettingsService.SettingsChanged"/> and the section follows it.
/// </remarks>
public sealed class IgnoredAppsViewModel : ObservableObject, IDisposable
{
    private readonly ISettingsService _settings;
    private readonly IgnoredAppsEditor _editor;
    private readonly SessionApps _sessionApps;
    private readonly IExecutablePicker _picker;
    private readonly IAppInfoResolver _appInfo;
    private readonly IDebugLog _log;
    private readonly RelayCommand _addSelectedCommand;
    private IReadOnlyList<SessionApp> _availableApps = [];
    private SessionApp? _selectedAvailableApp;
    private bool _disposed;

    /// <param name="settings">The settings of the app, where the list is kept.</param>
    /// <param name="editor">Adds and removes the apps (with the browser confirmation).</param>
    /// <param name="sessionApps">The apps seen in this session.</param>
    /// <param name="picker">The open file dialog of the App.</param>
    /// <param name="appInfo">Name of an app chosen by its <c>.exe</c>.</param>
    /// <param name="log">Debug log.</param>
    public IgnoredAppsViewModel(
        ISettingsService settings,
        IgnoredAppsEditor editor,
        SessionApps sessionApps,
        IExecutablePicker picker,
        IAppInfoResolver appInfo,
        IDebugLog log)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(sessionApps);
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(appInfo);
        ArgumentNullException.ThrowIfNull(log);

        _settings = settings;
        _editor = editor;
        _sessionApps = sessionApps;
        _picker = picker;
        _appInfo = appInfo;
        _log = log;
        _addSelectedCommand = new RelayCommand(AddSelected, () => _selectedAvailableApp is not null);
        RemoveCommand = new RelayCommand<IgnoredApp>(Remove);
        BrowseCommand = new RelayCommand(Browse);
        _settings.SettingsChanged += OnSettingsChanged;
        Refresh();
    }

    /// <summary>The ignored apps, in the order they were added.</summary>
    public IReadOnlyList<IgnoredApp> Apps => _settings.Current.IgnoredApps;

    public bool HasApps => _settings.Current.IgnoredApps.Count > 0;

    /// <summary>Apps seen in this session that are not ignored yet and can be (see <see cref="IgnoredAppList.CanIgnore"/>).</summary>
    public IReadOnlyList<SessionApp> AvailableApps
    {
        get => _availableApps;
        private set
        {
            if (SetProperty(ref _availableApps, value))
            {
                OnPropertyChanged(nameof(HasAvailableApps));
            }
        }
    }

    public bool HasAvailableApps => _availableApps.Count > 0;

    /// <summary>The app of <see cref="AvailableApps"/> that <see cref="AddSelectedCommand"/> adds.</summary>
    public SessionApp? SelectedAvailableApp
    {
        get => _selectedAvailableApp;
        set
        {
            if (SetProperty(ref _selectedAvailableApp, value))
            {
                _addSelectedCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>"Adicionar" (add): adds <see cref="SelectedAvailableApp"/>.</summary>
    public ICommand AddSelectedCommand => _addSelectedCommand;

    /// <summary>"Procurar..." (browse): adds the app of an <c>.exe</c> chosen by the user.</summary>
    public ICommand BrowseCommand { get; }

    /// <summary>"Remover" (remove): removes the <see cref="IgnoredApp"/> given as the parameter.</summary>
    public ICommand RemoveCommand { get; }

    /// <summary>Reads the apps seen in this session again, e.g. when the window is shown.</summary>
    public void Refresh()
    {
        var ignored = _settings.Current.IgnoredApps;
        var available = _sessionApps.GetApps()
            .Where(a => IgnoredAppList.CanIgnore(a.AppId) && !IgnoredAppList.Contains(ignored, a.AppId))
            .ToList();
        var selectedId = _selectedAvailableApp?.AppId;
        AvailableApps = available;
        SelectedAvailableApp = available.FirstOrDefault(a => IgnoredAppList.AppIdComparer.Equals(a.AppId, selectedId));
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _settings.SettingsChanged -= OnSettingsChanged;
    }

    private void AddSelected()
    {
        // CanExecute keeps the button disabled without a selection.
        var app = _selectedAvailableApp!;
        _editor.Add(app.AppId, app.DisplayName);
    }

    private void Remove(IgnoredApp? app)
    {
        if (app is not null)
        {
            _editor.Remove(app.AppId);
        }
    }

    private void Browse()
    {
        var path = _picker.PickExecutable();
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        string appId;
        try
        {
            appId = AppIds.FromExecutablePath(path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            _log.Write($"Ignore list: invalid executable path '{path}'.", ex);
            return;
        }

        _editor.Add(appId, _appInfo.Resolve(appId, packageFamilyName: null).DisplayName);
    }

    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e)
    {
        if (e.Previous.IgnoredApps.SequenceEqual(e.Current.IgnoredApps))
        {
            return;
        }

        OnPropertyChanged(nameof(Apps));
        OnPropertyChanged(nameof(HasApps));
        Refresh();
    }
}
