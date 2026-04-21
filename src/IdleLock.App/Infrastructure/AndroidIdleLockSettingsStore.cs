using Android.Content;
using IdleLock.Core.Settings;

namespace IdleLock.App.Infrastructure;

public sealed class AndroidIdleLockSettingsStore : IIdleLockSettingsStore
{
    private const string PreferencesName = "idlelock.settings";
    private const string PermissionDisclosureAcceptedKey = "permission_disclosure_accepted";
    private const string IdleLockEnabledKey = "idle_lock_enabled";
    private const string TimeoutMinutesKey = "timeout_minutes";
    private const string MediaPauseEnabledKey = "media_pause_enabled";
    private const string MediaBlockListKey = "media_block_list";

    private readonly Context _context;

    public AndroidIdleLockSettingsStore(Context context)
    {
        _context = context.ApplicationContext ?? context;
    }

    public IdleLockSettings Load()
    {
        var preferences = Preferences;
        var defaults = IdleLockSettings.Defaults;
        return defaults with
        {
            PermissionDisclosureAccepted = preferences.GetBoolean(PermissionDisclosureAcceptedKey, defaults.PermissionDisclosureAccepted),
            IdleLockEnabled = preferences.GetBoolean(IdleLockEnabledKey, defaults.IdleLockEnabled),
            TimeoutMinutes = preferences.GetInt(TimeoutMinutesKey, defaults.TimeoutMinutes),
            MediaPauseEnabled = preferences.GetBoolean(MediaPauseEnabledKey, defaults.MediaPauseEnabled),
            MediaAppBlockList = PackageListParser.Parse(preferences.GetString(MediaBlockListKey, string.Empty))
        };
    }

    public void Save(IdleLockSettings settings)
    {
        var validation = IdleLockSettings.ValidateTimeoutMinutes(settings.TimeoutMinutes);
        if (!validation.IsValid)
        {
            throw new ArgumentOutOfRangeException(nameof(settings), validation.ErrorMessage);
        }

        var editor = Preferences.Edit()!;
        editor.PutBoolean(PermissionDisclosureAcceptedKey, settings.PermissionDisclosureAccepted);
        editor.PutBoolean(IdleLockEnabledKey, settings.IdleLockEnabled);
        editor.PutInt(TimeoutMinutesKey, settings.TimeoutMinutes);
        editor.PutBoolean(MediaPauseEnabledKey, settings.MediaPauseEnabled);
        editor.PutString(MediaBlockListKey, PackageListParser.Serialize(settings.MediaAppBlockList));
        editor.Apply();
    }

    private ISharedPreferences Preferences =>
        _context.GetSharedPreferences(PreferencesName, FileCreationMode.Private)!;
}
