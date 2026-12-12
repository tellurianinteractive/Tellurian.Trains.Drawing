namespace Tellurian.Trains.Drawing.App.Settings;

/// <summary>What is known of the API key in the settings (AP-8). Only with a valid one is the Module Registry used.</summary>
public enum ApiKeyState
{
    /// <summary>No key is entered.</summary>
    None,
    /// <summary>It can't be a key, e.g. since it isn't all of it; it is never sent.</summary>
    Malformed,
    /// <summary>The Registry hasn't been asked yet, or couldn't be reached.</summary>
    NotChecked,
    /// <summary>The Registry didn't accept it. It isn't sent again unless the user asks, since the Registry blocks those who keep sending such keys.</summary>
    Rejected,
    /// <summary>The Registry has accepted it.</summary>
    Valid,
}
