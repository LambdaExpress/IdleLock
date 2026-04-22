namespace IdleLock.Core.Diagnostics;

public interface IIdleLockDiagnosticsStore
{
    IdleLockDiagnostics Load();
}
