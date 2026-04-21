namespace IdleLock.Core.Settings;

public interface IIdleLockSettingsStore
{
    IdleLockSettings Load();
    void Save(IdleLockSettings settings);
}
