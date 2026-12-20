using UnityEngine;

/// <summary>Name of the player on this device, always safe to send to other players.</summary>
public static class LocalPlayerName
{
    const string NameKey = "name";              // written by Account
    const string GuestNumberKey = "guest_number";

    /// <summary>The chosen name, or a stable "Player 1234" for who skipped the name panel.</summary>
    public static string Get()
    {
        string name = PlayerNames.Clean(PlayerPrefs.GetString(NameKey));
        if (name.Length > 0) return name;

        if (!PlayerPrefs.HasKey(GuestNumberKey)) PlayerPrefs.SetInt(GuestNumberKey, Random.Range(1000, 10000));
        return "Player " + PlayerPrefs.GetInt(GuestNumberKey);
    }
}
