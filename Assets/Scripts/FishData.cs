using UnityEngine;

// Описание одного вида рыбы. Создаётся через ПКМ в Project > Create > Fishing > Fish
[CreateAssetMenu(fileName = "Fish", menuName = "Fishing/Fish")]
public class FishData : ScriptableObject
{
    public string id;
    public string displayName;
    public Sprite icon;
    [TextArea] public string description;
    public FishRarity rarity;
    public FishMovement movement;
    public HourRange[] activeHours = { new HourRange(0, 24) };

    [Tooltip("0 - спокойная, 1 - очень вёрткая")]
    [Range(0f, 1f)] public float difficulty = 0.3f;

    public int sellPrice = 10;

    [Tooltip("Шанс клёва относительно других рыб в пуле")]
    public int weight = 10;

    public bool IsActive(float hour)
    {
        if (activeHours == null || activeHours.Length == 0) return true;
        foreach (var range in activeHours)
            if (range.Contains(hour)) return true;
        return false;
    }

    public string ActivityLabel()
    {
        if (activeHours == null || activeHours.Length == 0) return "Круглосуточно";
        return string.Join(" и ", System.Array.ConvertAll(activeHours,
            range => range.start == 0 && range.end == 24 ? "Круглосуточно" : $"{range.start:00}:00–{range.end:00}:00"));
    }
}

public enum FishRarity { Common, Uncommon, Rare, Legendary }
public enum FishMovement { Calm, SmallSteps, Bursts, Bottom, Wide, DashPause, Heavy, Unpredictable, Sterlet }

[System.Serializable]
public struct HourRange
{
    [Range(0, 24)] public int start;
    [Range(0, 24)] public int end;
    public HourRange(int start, int end) { this.start = start; this.end = end; }
    public bool Contains(float hour) => start == end || (start < end ? hour >= start && hour < end : hour >= start || hour < end);
}
