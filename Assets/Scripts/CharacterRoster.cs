using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Which characters the game offers. A character's id is its prefab name in Resources/PhotonPrefabs: it is saved in
/// PlayerPrefs and sent to the rival, so never rename one.
/// </summary>
public static class CharacterRoster
{
    /// <summary>The Ready mascot: free for everybody, first of the list, and the stand-in for any missing character.</summary>
    public const string Classic = "chr_costume1";

    const string SelectedKey = "SelectedChar", CoinsKey = "CoinsCollected";
    const int PricePaid = 20; // MainMenu.characterPrice when these characters were on sale
    const string Beach = "chr_sumo2";

    // Retired by Alejandro (2026-12-21): not about games, or seasonal. Prefabs stay on disk: seasonal ones may return as events.
    static readonly string[] Retired =
    {
        Beach,           // beach
        "chr_suit1",     // chef
        "chr_ponytail2", // cowboy
        "chr_naked5",    // firefighter
        "chr_beardo4",   // christmas
        "chr_butcher",   // pumpkin
    };

    /// <summary>The list to show: classic first, then the others in their scene order, without the retired ones.</summary>
    public static GameObject[] Offered(IEnumerable<GameObject> sceneList)
    {
        var others = sceneList.Where(c => c != null && c.name != Classic && !Retired.Contains(c.name));
        return new[] { LoadPrefab(Classic) }.Concat(others).ToArray();
    }

    /// <summary>
    /// Prefab for a saved or received id. Retired or unknown ids give the classic one: a rival with an older version
    /// can still send them.
    /// </summary>
    public static GameObject LoadPrefab(string id)
    {
        GameObject prefab = Retired.Contains(id) ? null : Resources.Load<GameObject>("PhotonPrefabs/" + id);
        return prefab != null ? prefab : Resources.Load<GameObject>("PhotonPrefabs/" + Classic);
    }

    /// <summary>Moves a save off the retired characters and gives back what was paid for them. Safe to call on every start.</summary>
    public static void MigrateSave()
    {
        // Always, not only when missing: older versions sold the classic one and saved 0 ("seen, not bought").
        PlayerPrefs.SetInt(Classic, 1);
        if (Retired.Contains(PlayerPrefs.GetString(SelectedKey))) PlayerPrefs.SetString(SelectedKey, Classic);

        int refund = Retired.Count(WasBought) * PricePaid;
        if (refund > 0) PlayerPrefs.SetInt(CoinsKey, PlayerPrefs.GetInt(CoinsKey) + refund);
        // Deleting the ownership is what makes the refund happen only once.
        foreach (string id in Retired) PlayerPrefs.DeleteKey(id);
        PlayerPrefs.Save();
    }

    static bool WasBought(string id)
    {
        if (PlayerPrefs.GetInt(id) != 1) return false;
        // Beach was the free starter of the 20-character list. In the older 80-character list it was the last one and
        // was sold; getting there meant passing chr_suit3 (only in that list), which left its key in the save.
        return id != Beach || PlayerPrefs.HasKey("chr_suit3");
    }
}
