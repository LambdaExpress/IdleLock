using Android.App;
using Android.OS;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using IdleLock.App.Infrastructure;
using IdleLock.Core.Diagnostics;
using IdleLock.Core.Settings;

namespace IdleLock.App;

[Activity(Label = "IdleLock", MainLauncher = true, Exported = true)]
public sealed class MainActivity : Activity
{
    private AndroidIdleLockSettingsStore? _settingsStore;
    private AndroidDiagnosticsStore? _diagnosticsStore;
    private TextView? _permissionStatus;
    private TextView? _diagnosticsStatus;
    private Switch? _idleLockSwitch;
    private Switch? _mediaPauseSwitch;
    private EditText? _timeoutInput;
    private EditText? _allowListInput;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        _settingsStore = new AndroidIdleLockSettingsStore(this);
        _diagnosticsStore = new AndroidDiagnosticsStore(this);

        SetContentView(BuildContentView());
        RefreshUi();
    }

    protected override void OnResume()
    {
        base.OnResume();
        RefreshUi();
    }

    private View BuildContentView()
    {
        var scrollView = new ScrollView(this);
        var root = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        root.SetPadding(32, 32, 32, 32);
        scrollView.AddView(root);

        var title = new TextView(this)
        {
            Text = "IdleLock",
            TextSize = 28
        };
        root.AddView(title);

        _permissionStatus = AddText(root, string.Empty);
        _diagnosticsStatus = AddText(root, string.Empty);

        _idleLockSwitch = new Switch(this)
        {
            Text = "Enable idle lock"
        };
        root.AddView(_idleLockSwitch);

        _timeoutInput = new EditText(this)
        {
            Hint = "Timeout minutes",
            InputType = Android.Text.InputTypes.ClassNumber
        };
        root.AddView(_timeoutInput);

        _mediaPauseSwitch = new Switch(this)
        {
            Text = "Pause video before locking"
        };
        root.AddView(_mediaPauseSwitch);

        _allowListInput = new EditText(this)
        {
            Hint = "Video app package allowlist, comma separated",
            Gravity = GravityFlags.Top
        };
        _allowListInput.SetMinLines(2);
        root.AddView(_allowListInput);

        AddButton(root, "Save settings", SaveSettings);
        AddButton(root, "Open accessibility settings", () => StartActivity(AndroidPermissionStatus.CreateAccessibilitySettingsIntent()));
        AddButton(root, "Open notification listener settings", () => StartActivity(AndroidPermissionStatus.CreateNotificationListenerSettingsIntent()));

        return scrollView;
    }

    private static TextView AddText(LinearLayout root, string text)
    {
        var textView = new TextView(root.Context)
        {
            Text = text,
            TextSize = 15
        };
        textView.SetPadding(0, 16, 0, 16);
        root.AddView(textView);
        return textView;
    }

    private static void AddButton(LinearLayout root, string text, Action action)
    {
        var button = new Button(root.Context)
        {
            Text = text
        };
        button.Click += (_, _) => action();
        root.AddView(button);
    }

    private void SaveSettings()
    {
        if (_settingsStore is null || _idleLockSwitch is null || _mediaPauseSwitch is null ||
            _timeoutInput is null || _allowListInput is null)
        {
            return;
        }

        if (!int.TryParse(_timeoutInput.Text, out var timeoutMinutes))
        {
            ShowMessage("Enter a whole number of minutes.");
            return;
        }

        var validation = IdleLockSettings.ValidateTimeoutMinutes(timeoutMinutes);
        if (!validation.IsValid)
        {
            ShowMessage(validation.ErrorMessage ?? "Timeout is invalid.");
            return;
        }

        var settings = _settingsStore.Load() with
        {
            IdleLockEnabled = _idleLockSwitch.Checked,
            TimeoutMinutes = timeoutMinutes,
            MediaPauseEnabled = _mediaPauseSwitch.Checked,
            VideoAppAllowList = AllowListParser.Parse(_allowListInput.Text)
        };

        _settingsStore.Save(settings);
        HideKeyboard();
        ShowMessage("Settings saved.");
        RefreshUi();
    }

    private void RefreshUi()
    {
        if (_settingsStore is null || _diagnosticsStore is null)
        {
            return;
        }

        var settings = _settingsStore.Load();
        var diagnostics = _diagnosticsStore.Load();
        var accessibilityEnabled = AndroidPermissionStatus.IsAccessibilityServiceEnabled(this);
        var mediaAccessEnabled = AndroidPermissionStatus.IsNotificationListenerEnabled(this);

        if (_idleLockSwitch is not null)
        {
            _idleLockSwitch.Checked = settings.IdleLockEnabled;
        }

        if (_mediaPauseSwitch is not null)
        {
            _mediaPauseSwitch.Checked = settings.MediaPauseEnabled;
        }

        if (_timeoutInput is not null)
        {
            _timeoutInput.Text = settings.TimeoutMinutes.ToString();
        }

        if (_allowListInput is not null)
        {
            _allowListInput.Text = AllowListParser.Serialize(settings.VideoAppAllowList);
        }

        if (_permissionStatus is not null)
        {
            _permissionStatus.Text =
                $"Accessibility: {(accessibilityEnabled ? "enabled" : "disabled")}\n" +
                $"Media access: {(mediaAccessEnabled ? "enabled" : "disabled")}";
        }

        if (_diagnosticsStatus is not null)
        {
            _diagnosticsStatus.Text = FormatDiagnostics(diagnostics, settings);
        }
    }

    private static string FormatDiagnostics(IdleLockDiagnostics diagnostics, IdleLockSettings settings)
    {
        return
            $"Timeout: {settings.TimeoutMinutes} minute(s)\n" +
            $"Monitoring: {(diagnostics.MonitoringActive ? "active" : "inactive")}\n" +
            $"Screen: {(diagnostics.ScreenOn ? "on" : "off")}\n" +
            $"Last touch: {FormatInstant(diagnostics.LastTouchAt)}\n" +
            $"Touch events: {diagnostics.TouchEventCount}\n" +
            $"Last lock: {diagnostics.LastLockOutcome}\n" +
            $"Last media pause: {diagnostics.LastMediaPauseOutcome}";
    }

    private static string FormatInstant(DateTimeOffset? instant)
    {
        return instant?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "never";
    }

    private void ShowMessage(string message)
    {
        Toast.MakeText(this, message, ToastLength.Short)?.Show();
    }

    private void HideKeyboard()
    {
        var inputMethodManager = GetSystemService(InputMethodService) as InputMethodManager;
        inputMethodManager?.HideSoftInputFromWindow(CurrentFocus?.WindowToken, HideSoftInputFlags.None);
    }
}
