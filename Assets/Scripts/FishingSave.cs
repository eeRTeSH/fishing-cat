using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class FishCount
{
    public string id;
    public int count;
    public FishCount(string id, int count) { this.id = id; this.count = count; }
}

[Serializable]
public class FishingQuest
{
    public List<FishCount> required = new List<FishCount>();
    public int money;
    public int worms;
}

public enum BaitChoice { None, Worm, Lure }

[Serializable]
public class FishingSave
{
    public int version = 1;
    public int money;
    public int worms = 5;
    public int groundbait;
    public bool ownsLure;
    public BaitChoice bait = BaitChoice.Worm;
    public int boostedBites;
    public int day = 1;
    public float minute = 480;
    public List<FishCount> inventory = new List<FishCount>();
    public List<FishCount> collection = new List<FishCount>();
    public List<FishingQuest> quests = new List<FishingQuest>();

    public static int Count(List<FishCount> list, string id) => list.Find(x => x.id == id)?.count ?? 0;
    public static void Add(List<FishCount> list, string id, int amount)
    {
        var entry = list.Find(x => x.id == id);
        if (entry == null) { entry = new FishCount(id, 0); list.Add(entry); }
        entry.count = Mathf.Max(0, entry.count + amount);
    }
}

[Serializable]
public class FishingSettings
{
    public float music = 0.4f;
    public float effects = 0.65f;
    public bool parallax = true;
    public bool fullscreen = true;
}

public static class FishingStorage
{
#if UNITY_EDITOR
    public static string TestDirectory;
    static string DirectoryPath => TestDirectory ?? Application.persistentDataPath;
#else
    static string DirectoryPath => Application.persistentDataPath;
#endif
    public static string SavePath => Path.Combine(DirectoryPath, "fishing-save.json");
    public static string SettingsPath => Path.Combine(DirectoryPath, "fishing-settings.json");
    public static bool Exists => File.Exists(SavePath) || File.Exists(SavePath + ".bak");
    public static string LastError { get; private set; }

    public static FishingSave Load()
    {
        LastError = null;
        foreach (var path in new[] { SavePath, SavePath + ".bak" })
        {
            try
            {
                if (!File.Exists(path)) continue;
                var data = JsonUtility.FromJson<FishingSave>(File.ReadAllText(path));
                if (data == null || data.version != 1 || data.inventory == null || data.collection == null || data.quests == null)
                    throw new InvalidDataException("Некорректный формат сохранения");
                if (data.money < 0 || data.worms < 0 || data.groundbait < 0 || data.day < 1 ||
                    float.IsNaN(data.minute) || data.minute < 0 || data.minute >= 1440 ||
                    data.inventory.Exists(x => x == null || x.count < 0) ||
                    data.collection.Exists(x => x == null || x.count < 0) ||
                    data.quests.Exists(q => q == null || q.required == null || q.required.Count == 0 || q.required.Exists(x => x == null || x.count <= 0)))
                    throw new InvalidDataException("Повреждённые значения сохранения");
                return data;
            }
            catch (Exception ex) { LastError = ex.Message; Debug.LogWarning($"Не удалось загрузить {path}: {ex.Message}"); }
        }
        return null;
    }

    public static bool Save(FishingSave data)
    {
        try { Write(SavePath, JsonUtility.ToJson(data, true)); LastError = null; return true; }
        catch (Exception ex) { LastError = ex.Message; Debug.LogError($"Ошибка сохранения: {ex.Message}"); return false; }
    }

    public static FishingSettings LoadSettings()
    {
        try { return File.Exists(SettingsPath) ? JsonUtility.FromJson<FishingSettings>(File.ReadAllText(SettingsPath)) ?? new FishingSettings() : new FishingSettings(); }
        catch { return new FishingSettings(); }
    }

    public static void SaveSettings(FishingSettings settings)
    {
        try { Write(SettingsPath, JsonUtility.ToJson(settings, true)); }
        catch (Exception ex) { Debug.LogWarning($"Настройки не сохранены: {ex.Message}"); }
    }

    static void Write(string path, string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp = path + ".tmp";
        File.WriteAllText(temp, json);
        if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
        else File.Move(temp, path);
    }
}
