namespace IdleLock.App.Presentation;

public interface ITextProvider
{
    string Get(string key);

    string Format(string key, params object[] args);
}
