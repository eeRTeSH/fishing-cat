using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static FishingUi;

public class FishingBootstrap : MonoBehaviour
{
    public GameCatalog catalog;

    void OnEnable()
    {
        if (!catalog) return;
        FishingUi.Catalog = catalog;
        FishingUi.Font = catalog.interfaceFont ? catalog.interfaceFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    void Awake()
    {
        if (!catalog || catalog.fish == null || catalog.fish.Length == 0)
        {
            Debug.LogError("Не назначен GameCatalog. Выполните Fishing Cat / Prepare Prototype в редакторе.");
            enabled = false; return;
        }
        FishingUi.Font = catalog.interfaceFont ? catalog.interfaceFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        FishingUi.Catalog = catalog;
        var session = gameObject.AddComponent<FishingSession>(); session.catalog = catalog;
        if (!Application.isEditor) Screen.SetResolution(1920, 1080, session.Settings.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        var canvasGo = new GameObject("Fishing Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
        if (!EventSystem.current)
        {
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        var scene = gameObject.AddComponent<FishingScenery>(); scene.session = session; scene.Build(canvasGo.GetComponent<RectTransform>());
        var minigame = gameObject.AddComponent<FishingMinigame>();
        var controller = gameObject.AddComponent<FishingController>(); scene.controller = controller;
        var castArea = Rect("Cast area (water only)", canvas.transform, 760, 430, 1110, 470);
        var panel = Rect("Fishing minigame", canvas.transform, 1560, 140, 285, 800);
        Surface("Frame", panel, 0, 0, 285, 800);
        Label(panel, "Удерживай ЛКМ", 10, 5, 265, 55, 24, TextAnchor.MiddleCenter);
        var track = Box("Track", panel, 35, 75, 135, 640, new Color(0.72f, 0.81f, 0.77f)).rectTransform;
        var zone = Box("Player zone", track, 0, 0, 135, 180, new Color(0.4f, 0.68f, 0.43f, 0.8f)).rectTransform;
        zone.anchorMin = zone.anchorMax = new Vector2(0.5f, 0); zone.pivot = new Vector2(0.5f, 0); zone.anchoredPosition = Vector2.zero;
        var fish = Icon(track, catalog.fish[0].icon, 0, 0, 92, 65).rectTransform;
        fish.anchorMin = fish.anchorMax = new Vector2(0.5f, 0); fish.pivot = new Vector2(0.5f, 0.5f); fish.anchoredPosition = Vector2.zero;
        Box("Progress background", panel, 200, 75, 35, 640, new Color(0.75f, 0.73f, 0.65f));
        var fill = Box("Catch progress", panel, 200, 75, 35, 640, Green);
        fill.sprite = catalog.cell; fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Vertical; fill.fillOrigin = 0;
        Label(panel, "Держи рыбу\nв зелёной зоне", 10, 725, 265, 65, 22, TextAnchor.MiddleCenter);
        minigame.Configure(session, panel.gameObject, track, zone, fish, fill);
        controller.Configure(session, minigame, scene.bobber.gameObject, scene.bite.gameObject, castArea);
        var ui = gameObject.AddComponent<FishingInterface>(); ui.session = session; ui.controller = controller; ui.scenery = scene; ui.canvas = canvasGo.GetComponent<RectTransform>(); ui.Build();
        session.Notice += message => { if (message.Contains("Добавлена") || message.Contains("Новый вид")) scene.Play(catalog.catchSound); };
    }
}
