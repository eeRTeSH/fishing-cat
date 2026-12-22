using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static FishingUi;

public class FishingInterface : MonoBehaviour
{
    public FishingSession session;
    public FishingController controller;
    public FishingScenery scenery;
    public RectTransform canvas;
    RectTransform hud, window, modal, tooltip;
    Text clock, wallet, status, toast, tooltipText;
    string page = "main";
    string settingsBack = "main";
    bool selling;
    int buyWorms, buyLure, buyGroundbait;
    readonly Dictionary<string, int> sale = new Dictionary<string, int>();
    float toastTime;
    Vector2 scrollPosition;

    void OnGUI()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (modal) { CloseModal(); return; }
            if (page == "") Open("pause");
            else if (page == "pause") Open("");
            else Open(page == "settings" ? settingsBack : "");
        }
    }

    public void Build()
    {
        hud = Rect("HUD", canvas, 0, 0, 1920, 1080);
        HudButton("Меню", session.catalog.menuIcon, 35, () => Open("pause"));
        HudButton("Магазин", session.catalog.shopIcon, 155, () => OpenShop());
        HudButton("Инвентарь", session.catalog.inventoryIcon, 275, () => Open("inventory"));
        HudButton("Задания", session.catalog.tasksIcon, 395, () => Open("quests"));
        Surface("Clock and wallet", hud, 1460, 20, 430, 135, false);
        clock = Label(hud, "", 1480, 25, 390, 65, 30, TextAnchor.MiddleRight);
        wallet = Label(hud, "", 1480, 95, 390, 45, 25, TextAnchor.MiddleRight);
        var toastBox = Surface("Notice", canvas, 510, 160, 900, 110, false);
        toast = Label(toastBox.transform, "", 20, 5, 860, 100, 26, TextAnchor.MiddleCenter);
        toastBox.gameObject.SetActive(false);
        tooltip = Rect("Tooltip", canvas, 0, 0, 360, 60);
        Surface("Paper", tooltip, 0, 0, 360, 60, false);
        tooltipText = Label(tooltip, "", 12, 0, 336, 60, 24);
        tooltip.gameObject.SetActive(false);
        session.Notice += Notify;
        session.Notice += message => { if (message.Contains("Добавлена") || message.Contains("Новый вид")) scenery.Play(session.catalog.catCatchSound); };
        controller.StateChanged += OnFishingState;
        Open("main");
    }

    void HudButton(string title, Sprite sprite, float x, UnityEngine.Events.UnityAction click)
    {
        var button = IconButton(hud, title, sprite, x, 25, click);
        var hover = button.gameObject.AddComponent<FishingHover>(); hover.caption = title; hover.owner = this;
    }

    void Update()
    {
        if (hud == null) return;
        bool fishing = controller.Current == FishingController.State.Minigame;
        hud.gameObject.SetActive(session.Playing && page == "" && !fishing);
        if (session.Data != null)
        {
            int minute = Mathf.FloorToInt(session.Data.minute);
            clock.text = $"День {session.Data.day}  ·  {minute / 60:00}:{minute % 60:00}";
            wallet.text = $"{session.Data.money} монет";
        }
        if (toastTime > 0) { toastTime -= Time.unscaledDeltaTime; if (toastTime <= 0) toast.transform.parent.gameObject.SetActive(false); }
        if (tooltip.gameObject.activeSelf && Mouse.current != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, Mouse.current.position.ReadValue(), null, out var point);
            float x = point.x + canvas.rect.width * canvas.pivot.x;
            float y = canvas.rect.height * (1 - canvas.pivot.y) - point.y;
            tooltip.anchoredPosition = new Vector2(Mathf.Clamp(x + 22, 0, 1550), -Mathf.Clamp(y + 20, 0, 1000));
            tooltip.SetAsLastSibling();
        }
    }

    public void Notify(string message)
    {
        toast.text = message; toastTime = 4;
        toast.transform.parent.gameObject.SetActive(true); toast.transform.parent.SetAsLastSibling();
    }

    public void ShowTooltip(string message)
    {
        if (!tooltip) return;
        tooltip.gameObject.SetActive(!string.IsNullOrEmpty(message)); tooltipText.text = message;
    }

    void OnFishingState(FishingController.State state)
    {
        if (state == FishingController.State.Waiting) { scenery.Play(session.catalog.castSound); scenery.Play(session.catalog.catCastSound); }
        if (state == FishingController.State.Bite) scenery.Play(session.catalog.biteSound);
    }

    void ClearWindow()
    {
        ShowTooltip(null);
        if (modal) { modal.gameObject.SetActive(false); Destroy(modal.gameObject); modal = null; }
        if (window) { window.gameObject.SetActive(false); Destroy(window.gameObject); }
    }

    void Open(string target)
    {
        ClearWindow(); page = target; session.Paused = target != "";
        if (target == "") return;
        window = Rect("Window " + target, canvas, 0, 0, 1920, 1080);
        Box("Shade", window, 0, 0, 1920, 1080, new Color(0.08f, 0.13f, 0.14f, 0.55f), true);
        if (target == "main") { MainMenu(); return; }
        Surface("Paper", window, 200, 125, 1520, 830);
        string title = target == "pause" ? "Тихий берег" : target == "inventory" ? "Инвентарь" : target == "collection" ? "Коллекция рыб" : target == "quests" ? "Заказы" : target == "shop" ? "Рыбная лавка" : "Настройки";
        Label(window, title, 250, 145, 1100, 65, 38);
        Button(window, "×", 1580, 125, 110, 100, () => Open(target == "settings" ? settingsBack : ""));
        switch (target)
        {
            case "pause": PauseMenu(); break;
            case "inventory": Inventory(); break;
            case "collection": Collection(); break;
            case "quests": Quests(); break;
            case "shop": Shop(); break;
            case "settings": Settings(); break;
        }
    }

    void MainMenu()
    {
        Label(window, "КОТ-РЫБАК", 480, 190, 960, 100, 64, TextAnchor.MiddleCenter);
        Label(window, "Неспешная рыбалка на тихом берегу", 480, 300, 960, 60, 30, TextAnchor.MiddleCenter);
        MenuButton(window, "Продолжить", 700, 405, 520, 92, () => StartGame(false)).interactable = FishingStorage.Exists;
        MenuButton(window, "Новая игра", 700, 520, 520, 92, () =>
        {
            if (FishingStorage.Exists) Confirm("Начать новую игру? Текущий прогресс будет заменён.", () => StartGame(true));
            else StartGame(true);
        });
        MenuButton(window, "Настройки", 700, 635, 520, 92, () => { settingsBack = "main"; Open("settings"); });
        MenuButton(window, "Выход", 700, 750, 520, 92, Quit);
    }

    void StartGame(bool fresh)
    {
        controller.Cancel(); session.StartGame(fresh);
        if (session.Playing) Open("");
    }

    void PauseMenu()
    {
        MenuButton(window, "Продолжить", 680, 270, 560, 92, () => Open(""));
        MenuButton(window, "В главное меню", 680, 385, 560, 92, () => { controller.Cancel(); session.ReturnToMenu(); Open("main"); });
        MenuButton(window, "Коллекция", 680, 500, 560, 92, () => Open("collection"));
        MenuButton(window, "Закрыть игру", 680, 615, 560, 92, Quit);
        MenuButton(window, "Настройки", 680, 745, 560, 82, () => { settingsBack = "pause"; Open("settings"); });
    }

    void Inventory()
    {
        Label(window, "Рыба", 260, 235, 900, 45, 28);
        int index = 0;
        foreach (var fish in session.catalog.fish)
        {
            int count = FishingSave.Count(session.Data.inventory, fish.id);
            if (count > 0) Cell(fish.displayName, fish.icon, count, index++, 300);
        }
        while (index < 12) Cell(null, null, 0, index++, 300);
        Label(window, "Наживка и припасы", 260, 570, 1100, 45, 28);
        SupplyCell("Червь", session.catalog.worm, session.Data.worms, 260);
        SupplyCell("Искусственная приманка", session.catalog.artificialBait, session.Data.ownsLure ? 1 : 0, 410);
        SupplyCell("Прикормка", session.catalog.groundbait, session.Data.groundbait, 560);
        Label(window, "Выбрать наживку:", 770, 630, 400, 40);
        Button(window, BaitCaption(BaitChoice.None), 770, 695, 220, 60, () => ChooseBait(BaitChoice.None));
        Button(window, BaitCaption(BaitChoice.Worm), 1010, 695, 220, 60, () => ChooseBait(BaitChoice.Worm)).interactable = session.Data.worms > 0;
        Button(window, BaitCaption(BaitChoice.Lure), 1250, 695, 350, 60, () => ChooseBait(BaitChoice.Lure)).interactable = session.Data.ownsLure;
        Button(window, "Использовать прикормку", 770, 790, 470, 60, () => { session.ActivateGroundbait(); Open("inventory"); }).interactable = session.Data.groundbait > 0 && session.Data.boostedBites == 0;
        Label(window, $"Прикормка: осталось поклёвок — {session.Data.boostedBites}", 770, 860, 790, 40, 23);
    }

    string BaitCaption(BaitChoice bait) => (session.Data.bait == bait ? "✓ " : "") + (bait == BaitChoice.None ? "Без наживки" : bait == BaitChoice.Worm ? "Червь" : "Искусственная приманка");
    Button MenuButton(Transform parent, string caption, float x, float y, float w, float h, UnityEngine.Events.UnityAction click)
    {
        var button = Button(parent, caption, x, y, w, h, click);
        var label = button.GetComponentInChildren<Text>();
        if (label) { label.fontSize = 31; label.resizeTextForBestFit = true; label.resizeTextMinSize = 22; label.resizeTextMaxSize = 31; }
        return button;
    }
    void ChooseBait(BaitChoice bait) { session.SetBait(bait); Open("inventory"); }

    void Cell(string name, Sprite icon, int count, int index, float top)
    {
        float x = 260 + index % 10 * 138; float y = top + index / 10 * 130;
        var cell = Surface("Inventory slot", window, x, y, 116, 116, true, true);
        if (name == null) return;
        Icon(cell.transform, icon, 12, 8, 92, 82);
        Label(cell.transform, count.ToString(), 10, 78, 96, 32, 23, TextAnchor.MiddleRight);
        var hover = cell.gameObject.AddComponent<FishingHover>(); hover.caption = name; hover.owner = this;
    }

    void SupplyCell(string name, Sprite icon, int count, float x)
    {
        var cell = Surface("Supply slot", window, x, 635, 116, 116, true, true);
        Icon(cell.transform, icon, 12, 8, 92, 82);
        Label(cell.transform, count.ToString(), 10, 78, 96, 32, 23, TextAnchor.MiddleRight);
        var hover = cell.gameObject.AddComponent<FishingHover>(); hover.caption = name; hover.owner = this;
    }

    void Collection()
    {
        int i = 0;
        foreach (var fish in session.catalog.fish)
        {
            int count = FishingSave.Count(session.Data.collection, fish.id);
            bool known = count > 0;
            float x = 255 + i % 2 * 715, y = 240 + i / 2 * 165; i++;
            Surface("Entry", window, x, y, 690, 150, false);
            Icon(window, fish.icon, x + 12, y + 24, 110, 95, known ? Color.white : Ink);
            Label(window, known ? fish.displayName + " · " + FishingSession.Rarity(fish.rarity) : "???", x + 140, y + 5, 535, 38, 25);
            Label(window, known ? fish.description : "Этот вид ещё не пойман.", x + 140, y + 44, 535, 45, 20);
            Label(window, known ? $"Клёв: {fish.ActivityLabel()}\nПоймано: {count}" : "???", x + 140, y + 90, 535, 55, 20);
        }
    }

    void Quests()
    {
        Label(window, "Заказы без ограничения времени. Рыба передаётся при обмене.", 260, 220, 1340, 55, 24);
        for (int i = 0; i < session.Data.quests.Count; i++)
        {
            int index = i; var quest = session.Data.quests[i]; float y = 300 + i * 195;
            Surface("Quest", window, 260, y, 1400, 175, false);
            string requirements = "";
            foreach (var item in quest.required)
            {
                var fish = session.catalog.Find(item.id);
                requirements += $"{fish.displayName}: {FishingSave.Count(session.Data.inventory, item.id)} / {item.count}\n";
            }
            Label(window, requirements.TrimEnd(), 285, y + 10, 670, 100, 26);
            Label(window, $"Награда: {quest.money} монет и {quest.worms} червей", 285, y + 112, 950, 45, 24);
            Button(window, "Обмен", 1320, y + 50, 300, 65, () => { session.Exchange(index); Open("quests"); }).interactable = session.CanExchange(quest);
        }
    }

    void OpenShop() { buyWorms = buyLure = buyGroundbait = 0; sale.Clear(); selling = false; scrollPosition = Vector2.zero; Open("shop"); }

    void Shop()
    {
        Label(window, $"Баланс: {session.Data.money} монет", 280, 225, 650, 45, 28);
        Button(window, selling ? "Купить" : "✓ Купить", 280, 290, 300, 60, () => { selling = false; Open("shop"); });
        Button(window, selling ? "✓ Продать" : "Продать", 600, 290, 300, 60, () => { selling = true; Open("shop"); });
        if (!selling)
        {
            ShopRow("Червь", session.catalog.worm, 2, buyWorms, 500, 385, n => buyWorms = n);
            ShopRow(session.Data.ownsLure ? "Приманка (уже куплена)" : "Искусственная приманка", session.catalog.artificialBait, 30, buyLure, session.Data.ownsLure ? 0 : 1, 525, n => buyLure = n);
            ShopRow("Прикормка", session.catalog.groundbait, 12, buyGroundbait, 50, 665, n => buyGroundbait = n);
        }
        else
        {
            var scroll = Rect("Fish list", window, 260, 375, 1400, 420);
            var bg = scroll.gameObject.AddComponent<Image>(); bg.color = new Color(0.9f, 0.88f, 0.78f);
            scroll.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Content", scroll, 0, 0, 1380, Mathf.Max(420, session.catalog.fish.Length * 140));
            int row = 0;
            foreach (var fish in session.catalog.fish)
            {
                var selected = fish;
                int amount = sale.TryGetValue(fish.id, out var n) ? n : 0;
                ShopRow(fish.displayName, fish.icon, fish.sellPrice, amount, FishingSave.Count(session.Data.inventory, fish.id), row++ * 140, value => sale[selected.id] = value, content, 0);
            }
            var sr = scroll.gameObject.AddComponent<ScrollRect>(); sr.content = content; sr.viewport = scroll; sr.horizontal = false; sr.scrollSensitivity = 35; sr.movementType = ScrollRect.MovementType.Clamped;
            sr.normalizedPosition = scrollPosition == Vector2.zero ? new Vector2(0, 1) : scrollPosition;
            sr.onValueChanged.AddListener(value => scrollPosition = value);
        }
        int total = BasketTotal();
        Label(window, $"Корзина: {total} монет", 280, 840, 700, 60, 28);
        Button(window, "Открыть корзину", 1190, 835, 440, 65, Basket).interactable = total > 0;
    }

    void ShopRow(string name, Sprite icon, int price, int amount, int max, float y, System.Action<int> assign, Transform parent = null, float x = 280)
    {
        parent = parent ? parent : window;
        Icon(parent, icon, x + 10, y + 10, 100, 95);
        Label(parent, $"{name} · {price} монет", x + 140, y + 5, 690, 50, 25);
        Label(parent, $"Выбрано: {amount} / {max}", x + 140, y + 60, 480, 45, 24);
        void Change(int value) { assign(Mathf.Clamp(value, 0, max)); Open("shop"); }
        Button(parent, "−", x + 780, y + 30, 65, 60, () => Change(amount - 1)).interactable = amount > 0;
        Button(parent, "+", x + 865, y + 30, 65, 60, () => Change(amount + 1)).interactable = amount < max;
        Button(parent, "+10", x + 950, y + 30, 110, 60, () => Change(amount + 10)).interactable = amount < max;
        Button(parent, "Сброс", x + 1080, y + 30, 190, 60, () => Change(0)).interactable = amount > 0;
    }

    int BasketTotal()
    {
        if (!selling) return buyWorms * 2 + buyLure * 30 + buyGroundbait * 12;
        int total = 0; foreach (var item in sale) total += session.catalog.Find(item.Key).sellPrice * item.Value;
        return total;
    }

    void Basket()
    {
        int total = BasketTotal();
        var root = Modal("В корзине");
        int row = 0;
        if (selling)
        {
            foreach (var item in sale)
            {
                if (item.Value <= 0) continue;
                var fish = session.catalog.Find(item.Key);
                if (fish) BasketRow(root, fish.icon, $"{fish.displayName} × {item.Value}", row++);
            }
        }
        else
        {
            if (buyWorms > 0) BasketRow(root, session.catalog.worm, $"Червь × {buyWorms}", row++);
            if (buyLure > 0) BasketRow(root, session.catalog.artificialBait, "Искусственная приманка × 1", row++);
            if (buyGroundbait > 0) BasketRow(root, session.catalog.groundbait, $"Прикормка × {buyGroundbait}", row++);
        }
        Label(root, $"Итого: {(selling ? "+" : "−")}{total} монет", 70, 510, 860, 55, 30);
        MenuButton(root, selling ? "Продать" : "Купить", 540, 610, 380, 75, () =>
        {
            bool success = selling ? session.Sell(sale) : session.Buy(buyWorms, buyLure, buyGroundbait);
            if (!success) { Notify("Сделка недоступна: проверьте деньги и количество товаров."); return; }
            buyWorms = buyLure = buyGroundbait = 0; sale.Clear(); Open("shop"); Notify("Готово!");
        }).interactable = selling || total <= session.Data.money;
        MenuButton(root, "Назад", 70, 610, 300, 75, CloseModal);
    }

    void BasketRow(Transform parent, Sprite sprite, string caption, int index)
    {
        float y = 105 + index * 125;
        var image = Icon(parent, sprite, 70, y, 100, 100);
        image.name = "Basket item icon";
        Label(parent, caption, 205, y + 20, 700, 60, 29, TextAnchor.MiddleLeft);
    }

    RectTransform Modal(string title)
    {
        if (modal) { modal.gameObject.SetActive(false); Destroy(modal.gameObject); }
        modal = Rect("Modal", canvas, 0, 0, 1920, 1080);
        Box("Shade", modal, 0, 0, 1920, 1080, new Color(0, 0, 0, 0.6f), true);
        var root = Rect("Dialog", modal, 460, 160, 1000, 760);
        Surface("Paper", root, 0, 0, 1000, 760);
        Label(root, title, 70, 35, 860, 65, 36);
        ShowTooltip(null); return root;
    }

    void CloseModal() { if (modal) { modal.gameObject.SetActive(false); Destroy(modal.gameObject); modal = null; } }
    void Confirm(string message, UnityEngine.Events.UnityAction action)
    {
        var root = Modal("Подтверждение");
        Label(root, message, 70, 160, 860, 260, 30);
        Button(root, "Отмена", 70, 610, 350, 65, CloseModal);
        Button(root, "Начать заново", 540, 610, 380, 65, action);
    }

    void Settings()
    {
        Volume("Музыка", session.Settings.music, 290, value => session.Settings.music = value);
        Volume("Звуки", session.Settings.effects, 420, value => session.Settings.effects = value);
        MenuButton(window, "Режим: " + (session.Settings.fullscreen ? "полноэкранный" : "оконный"), 300, 590, 900, 85, () =>
        {
            session.Settings.fullscreen = !session.Settings.fullscreen;
            Screen.SetResolution(1920, 1080, session.Settings.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            FishingStorage.SaveSettings(session.Settings); Open("settings");
        });
    }

    void Volume(string title, float value, float y, System.Action<float> assign)
    {
        Label(window, $"{title}: {Mathf.RoundToInt(value * 100)}%", 300, y, 700, 55, 30);
        void Change(float step) { assign(Mathf.Clamp01(value + step)); FishingStorage.SaveSettings(session.Settings); Open("settings"); }
        Button(window, "−", 1050, y, 100, 60, () => Change(-0.1f));
        Button(window, "+", 1180, y, 100, 60, () => Change(0.1f));
    }

    void Quit()
    {
        session.Save();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
