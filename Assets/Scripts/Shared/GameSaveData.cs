using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

[Serializable]
public sealed class GameSaveData
{
    public int schema = 1;
    public string scene;
    public int visitedRooms;
    public float remainingSeconds;
    public InventoryItemType[] inventory;
    public Room1GameController.SaveState room1;
    public Room2Rules.SaveState room2;
    public Room3Rules.SaveState room3;
    public Room4GameController.SaveState room4;
    public Room5GameController.SaveState room5;
    public bool room2Cleared;

    public void Validate()
    {
        if (schema != 1 || !IsGameScene(scene) || visitedRooms < 1 || visitedRooms > 31 ||
            (visitedRooms & RoomBit(scene)) == 0 || float.IsNaN(remainingSeconds) || float.IsInfinity(remainingSeconds) ||
            remainingSeconds < 0 || remainingSeconds > 3600 || inventory == null || inventory.Length > 12)
            throw new ArgumentException("Invalid save header.");
        var unique = new HashSet<InventoryItemType>();
        foreach (var item in inventory)
            if (!Enum.IsDefined(typeof(InventoryItemType), item) || !unique.Add(item)) throw new ArgumentException("Invalid saved inventory.");
        if ((scene == "HorrorRoom" && room1 == null) || (scene == "Room2" && room2 == null) ||
            (scene == "Room3" && room3 == null) || (scene == "Room4" && room4 == null) || (scene == "Room5" && room5 == null))
            throw new ArgumentException("Missing room state.");
        if ((visitedRooms & 2) != 0) new Room2Rules().RestoreSaveState(room2);
        if ((visitedRooms & 4) != 0) new Room3Rules().RestoreSaveState(room3);
        if ((visitedRooms & 8) != 0)
        {
            if (room4 == null || room4.route == null || room4.route.Length > 100000) throw new ArgumentException("Invalid map route.");
            foreach (var p in room4.route)
                if (float.IsNaN(p.x) || float.IsNaN(p.y) || p.x < 0 || p.x > 1536 || p.y < 0 || p.y > 1024)
                    throw new ArgumentException("Invalid map point.");
        }
        if ((visitedRooms & 16) != 0 && (room5 == null || room5.desks?.Length != 6 || room5.lastDesk < 0 || room5.lastDesk > 5))
            throw new ArgumentException("Invalid desk history.");
    }
    public static int RoomBit(string name) => name == "HorrorRoom" ? 1 : name == "Room2" ? 2 : name == "Room3" ? 4 : name == "Room4" ? 8 : name == "Room5" ? 16 : 0;
    public static bool IsGameScene(string name) => name == "HorrorRoom" || name == "Room2" || name == "Room3" || name == "Room4" || name == "Room5";
}

public static class GameSaveCodec
{
    [Serializable] private sealed class Envelope { public string payload; public string checksum; }
    public static string Encode(GameSaveData state)
    {
        state.Validate();
        string payload = JsonUtility.ToJson(state);
        return JsonUtility.ToJson(new Envelope { payload = payload, checksum = Hash(payload) });
    }
    public static bool TryDecode(string text, out GameSaveData state)
    {
        state = null;
        try
        {
            if (string.IsNullOrEmpty(text) || text.Length > 16000000) return false;
            var envelope = JsonUtility.FromJson<Envelope>(text);
            if (envelope == null || envelope.payload == null || envelope.checksum != Hash(envelope.payload)) return false;
            var parsed = JsonUtility.FromJson<GameSaveData>(envelope.payload);
            if (parsed == null) return false;
            parsed.Validate(); state = parsed; return true;
        }
        catch (Exception) { return false; }
    }
    private static string Hash(string text)
    {
        using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text)));
    }
}

// One logical game save; backup is only for damaged primary data. Test callers use an isolated prefix.
public sealed class GameSaveStore
{
    private readonly string key;
    public GameSaveStore(string key = "GhostGame.Save.v1") { this.key = key; }
    public bool HasData => PlayerPrefs.HasKey(key) || PlayerPrefs.HasKey(key + ".backup");
    public bool TryRead(out GameSaveData data) => GameSaveCodec.TryDecode(PlayerPrefs.GetString(key, ""), out data) ||
        GameSaveCodec.TryDecode(PlayerPrefs.GetString(key + ".backup", ""), out data);
    public void Write(GameSaveData data)
    {
        string encoded = GameSaveCodec.Encode(data);
        string previous = PlayerPrefs.GetString(key, "");
        if (GameSaveCodec.TryDecode(previous, out _)) PlayerPrefs.SetString(key + ".backup", previous);
        PlayerPrefs.SetString(key, encoded);
        PlayerPrefs.Save();
    }
    public void Clear()
    {
        PlayerPrefs.DeleteKey(key); PlayerPrefs.DeleteKey(key + ".backup"); PlayerPrefs.Save();
    }
}
