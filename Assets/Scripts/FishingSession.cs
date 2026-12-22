using System;
using System.Collections.Generic;
using UnityEngine;

public class FishingSession : MonoBehaviour
{
    public GameCatalog catalog;
    public FishingSave Data { get; private set; }
    public FishingSettings Settings { get; private set; }
    public bool Playing { get; private set; }
    public bool Paused { get; set; }
    public event Action Changed;
    public event Action<string> Notice;
    float saveTimer;

    void Awake() => Settings = FishingStorage.LoadSettings();

    void Update()
    {
        if (!Playing || Paused) return;
        Data.minute += Time.deltaTime; // 1 real second = 1 game minute.
        if (Data.minute >= 1440) { Data.minute -= 1440; Data.day++; }
        saveTimer += Time.deltaTime;
        if (saveTimer >= 30) Save();
    }

    public void StartGame(bool fresh)
    {
        var loaded = fresh ? new FishingSave() : FishingStorage.Load();
        if (loaded == null) { Notice?.Invoke("Не удалось прочитать сохранение. Файлы не изменены."); return; }
        Data = loaded;
        MigrateCarp(Data);
        while (Data.quests.Count < 3) Data.quests.Add(CreateQuest());
        Playing = true;
        Paused = false;
        Save();
        Changed?.Invoke();
    }

    public void ReturnToMenu() { Save(); Playing = false; Paused = true; }
    // Keep old catches, collection entries and orders when replacing the demo species.
    public static void MigrateCarp(FishingSave data)
    {
        foreach (var list in new[] { data.inventory, data.collection })
        {
            int amount = FishingSave.Count(list, "karp");
            list.RemoveAll(x => x.id == "karp");
            if (amount > 0) FishingSave.Add(list, "sterlyad", amount);
        }
        foreach (var quest in data.quests)
        {
            bool migrated = false;
            foreach (var item in quest.required)
                if (item.id == "karp") { item.id = "sterlyad"; migrated = true; }
            if (migrated)
            {
                // Preserve the promised premium for old orders after the replacement fish's price increases.
                int extra = 0;
                foreach (var item in quest.required) if (item.id == "sterlyad") extra += item.count * (120 - 40);
                quest.money += Mathf.CeilToInt(extra * 1.5f);
            }
        }
    }
    public void Save()
    {
        saveTimer = 0;
        if (Data != null && !FishingStorage.Save(Data)) Notice?.Invoke("Не удалось сохранить игру. Проверьте доступ к папке сохранений.");
    }

    public void SetBait(BaitChoice choice)
    {
        if (choice == BaitChoice.Lure && !Data.ownsLure) return;
        if (choice == BaitChoice.Worm && Data.worms <= 0) return;
        Data.bait = choice; Commit();
    }

    public bool ActivateGroundbait()
    {
        if (Data.groundbait <= 0 || Data.boostedBites > 0) return false;
        Data.groundbait--; Data.boostedBites = 5; Commit(); return true;
    }

    public float WaitMultiplier()
    {
        float speed = Data.bait == BaitChoice.Worm && Data.worms > 0 ? 3 : Data.bait == BaitChoice.Lure && Data.ownsLure ? 2 : 1;
        return (Data.boostedBites > 0 ? 0.7f : 1) / speed;
    }

    public void ConsumeBite()
    {
        if (Data.bait == BaitChoice.Worm && Data.worms > 0)
        {
            Data.worms--;
            if (Data.worms == 0) { Data.bait = BaitChoice.None; Notice?.Invoke("Черви закончились. Теперь ловим без наживки."); }
        }
        if (Data.boostedBites > 0) Data.boostedBites--;
        Commit();
    }

    public void Catch(FishData fish)
    {
        bool first = FishingSave.Count(Data.collection, fish.id) == 0;
        FishingSave.Add(Data.inventory, fish.id, 1);
        FishingSave.Add(Data.collection, fish.id, 1);
        Commit();
        Notice?.Invoke($"{fish.displayName} · {Rarity(fish.rarity)}{(first ? "\nНовый вид в коллекции!" : "\nДобавлена в инвентарь")}");
    }

    public FishData PickFish()
    {
        var pool = Array.FindAll(catalog.fish, f => f != null && f.weight > 0 && f.IsActive(Data.minute / 60));
        int total = 0;
        foreach (var fish in pool) total += fish.weight;
        if (total == 0) return null;
        int roll = UnityEngine.Random.Range(0, total);
        foreach (var fish in pool) { if (roll < fish.weight) return fish; roll -= fish.weight; }
        return pool[pool.Length - 1];
    }

    public bool Buy(int worms, int lures, int groundbait)
    {
        if (worms < 0 || lures < 0 || lures > 1 || groundbait < 0 || (lures > 0 && Data.ownsLure)) return false;
        long cost = worms * 2L + lures * 30L + groundbait * 12L;
        if (cost <= 0 || cost > Data.money || (long)Data.worms + worms > int.MaxValue || (long)Data.groundbait + groundbait > int.MaxValue) return false;
        Data.money -= (int)cost; Data.worms += worms; Data.groundbait += groundbait;
        if (lures > 0) Data.ownsLure = true;
        Commit(); return true;
    }

    public bool Sell(Dictionary<string, int> basket)
    {
        long total = 0;
        foreach (var entry in basket)
        {
            var fish = catalog.Find(entry.Key);
            if (fish == null || entry.Value < 0 || FishingSave.Count(Data.inventory, entry.Key) < entry.Value) return false;
            total += (long)fish.sellPrice * entry.Value;
        }
        if (total <= 0 || total + Data.money > int.MaxValue) return false;
        foreach (var entry in basket) FishingSave.Add(Data.inventory, entry.Key, -entry.Value);
        Data.money += (int)total; Commit(); return true;
    }

    public bool CanExchange(FishingQuest quest) => quest.required.TrueForAll(x => FishingSave.Count(Data.inventory, x.id) >= x.count);
    public bool Exchange(int index)
    {
        if (index < 0 || index >= Data.quests.Count) return false;
        var quest = Data.quests[index];
        if (!CanExchange(quest) || (long)Data.money + quest.money > int.MaxValue || (long)Data.worms + quest.worms > int.MaxValue) return false;
        foreach (var item in quest.required) FishingSave.Add(Data.inventory, item.id, -item.count);
        Data.money += quest.money; Data.worms += quest.worms;
        Data.quests[index] = CreateQuest(); Commit();
        Notice?.Invoke($"Заказ выполнен! +{quest.money} монет, +{quest.worms} червей"); return true;
    }

    FishingQuest CreateQuest()
    {
        var quest = new FishingQuest();
        var candidates = new List<FishData>(Array.FindAll(catalog.fish, f => f.rarity != FishRarity.Legendary));
        int types = UnityEngine.Random.Range(1, 3);
        int value = 0;
        for (int i = 0; i < types && candidates.Count > 0; i++)
        {
            int index = UnityEngine.Random.Range(0, candidates.Count);
            var fish = candidates[index]; candidates.RemoveAt(index);
            int count = UnityEngine.Random.Range(1, fish.rarity == FishRarity.Rare ? 3 : 6);
            quest.required.Add(new FishCount(fish.id, count)); value += fish.sellPrice * count;
        }
        quest.money = Mathf.CeilToInt(value * 1.5f); quest.worms = UnityEngine.Random.Range(2, 6);
        return quest;
    }

    void Commit() { Save(); Changed?.Invoke(); }
    public static string Rarity(FishRarity rarity) => new[] { "Обычная", "Необычная", "Редкая", "Легендарная" }[(int)rarity];
    void OnApplicationQuit() => Save();
    void OnApplicationPause(bool paused) { if (paused) Save(); }
}
