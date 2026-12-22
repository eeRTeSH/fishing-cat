using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static FishingUi;

public class FishingScenery : MonoBehaviour
{
    public FishingSession session;
    public FishingController controller;
    public RectTransform world;
    public Image sky, water, shore, foreground, night;
    public RectTransform cat, pier, bobber;
    public Text bite;
    public AudioSource music, effects;
    public Image Sun { get; private set; }
    public Image Moon { get; private set; }
    public float WaterOffset { get; private set; }
    public Image Rod => rod;
    public RectTransform[] Clouds { get; private set; }
    RectTransform waterLayer, cloudLayer;
    Image waterCopy, rod;
    RectTransform line;
    Material multiplyMaterial;
    float zoom, bobberPhase;
    const float WaterWidth = 1920;
    static readonly float[] Hours = { 0, 4, 6, 8, 12, 17, 19, 21, 24 };
    static readonly Color[] SkyColors =
    {
        new Color(.13f,.17f,.31f), new Color(.15f,.19f,.34f), new Color(.86f,.55f,.52f),
        new Color(.68f,.83f,.86f), new Color(.61f,.80f,.89f), new Color(.84f,.72f,.66f),
        new Color(.91f,.51f,.40f), new Color(.24f,.24f,.40f), new Color(.13f,.17f,.31f)
    };

    public void Build(RectTransform canvas)
    {
        var catalog = session.catalog;
        // Enlarge about the centre, not the top-left corner: no blank screen edges during zoom.
        world = Rect("Scenery", canvas, 0, 0, 1920, 1080);
        world.pivot = new Vector2(.5f, .5f); world.anchoredPosition = new Vector2(960, -540);
        sky = Box("Procedural sky", world, -250, -180, 2420, 1440, Color.white);
        Sun = Icon(world, catalog.sun, 0, 0, 150, 150);
        Moon = Icon(world, catalog.moon, 0, 0, 180, 180);
        cloudLayer = Rect("Cloud layers", world, 0, 0, 1920, 500);
        Clouds = new RectTransform[catalog.clouds != null ? catalog.clouds.Length : 0];
        for (int i = 0; i < Clouds.Length; i++)
        {
            float width = 410 + i * 55;
            Clouds[i] = Icon(cloudLayer, catalog.clouds[i], -180 + i * 700, 45 + i * 47, width, width / 2).rectTransform;
            Clouds[i].name = "Cloud " + (i + 1);
        }
        shore = Icon(world, catalog.distantShore, catalog.shorePosition.x, catalog.shorePosition.y, catalog.shoreSize.x, catalog.shoreSize.y);
        shore.name = "Distant shore";
        waterLayer = Rect("Scrolling water", world, catalog.waterPosition.x, catalog.waterPosition.y, catalog.waterSize.x, catalog.waterSize.y);
        water = Box("Water tile A", waterLayer, 0, 0, WaterWidth, 798, Color.white); water.sprite = catalog.water;
        waterCopy = Box("Water tile B", waterLayer, WaterWidth, 0, WaterWidth, 798, Color.white); waterCopy.sprite = catalog.water;
        // A third tile covers the left margin while the pair scrolls right.
        var left = Box("Water tile C", waterLayer, -WaterWidth, 0, WaterWidth, 798, Color.white); left.sprite = catalog.water;
        leftWater = left.rectTransform;
        pier = Icon(world, catalog.pier, catalog.pierPosition.x, catalog.pierPosition.y, catalog.pierSize.x, catalog.pierSize.y).rectTransform;
        pier.name = "Pier";
        cat = Icon(world, catalog.cat, catalog.catPosition.x, catalog.catPosition.y, catalog.catSize.x, catalog.catSize.y).rectTransform; cat.name = "Cat";
        foreground = Icon(world, catalog.grassFront, catalog.grassFrontPosition.x, catalog.grassFrontPosition.y, catalog.grassFrontSize.x, catalog.grassFrontSize.y); foreground.name = "Grass front";
        // Both rod exports share the same canvas and pivot. Their base remains fixed in the cat's paw.
        rod = Icon(world, catalog.rodIdle, catalog.rodPosition.x, catalog.rodPosition.y, catalog.rodSize.x, catalog.rodSize.y); rod.name = "Fishing rod";
        // The rod is created after the cat, so explicitly put the cat above it.
        // The line, bobber and bite marker are created later and remain above both.
        cat.SetSiblingIndex(rod.transform.GetSiblingIndex() + 1);
        line = Box("Cast fishing line", world, 0, 0, 1, 1, new Color(.95f,.95f,.90f,.8f)).rectTransform;
        line.pivot = new Vector2(0, .5f);
        bobber = Icon(world, catalog.bobber, catalog.bobberPosition.x, catalog.bobberPosition.y, catalog.bobberSize.x, catalog.bobberSize.y).rectTransform; bobber.name = "Bobber";
        bite = Label(world, "!", 1430, 610, 120, 130, 100, TextAnchor.MiddleCenter);
        // Dedicated multiplication pass is before ALL UI, including the minigame and tooltips.
        night = Box("Environment multiply", canvas, 0, 0, 1920, 1080, Color.white);
        if (catalog.environmentMultiply)
        {
            multiplyMaterial = new Material(catalog.environmentMultiply);
            night.material = multiplyMaterial;
        }
        music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.clip = catalog.music;
        effects = gameObject.AddComponent<AudioSource>();
        if (music.clip) music.Play();
        ApplyTime(8);
    }

    RectTransform leftWater;

    public static Color SkyColor(float hour)
    {
        hour = Mathf.Repeat(hour, 24);
        for (int i = 0; i < Hours.Length - 1; i++)
        {
            if (hour > Hours[i + 1]) continue;
            float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Hours[i], Hours[i + 1], hour));
            return Color.Lerp(SkyColors[i], SkyColors[i + 1], t);
        }
        return SkyColors[0];
    }

    public void ApplyTime(float hour)
    {
        hour = Mathf.Repeat(hour, 24);
        Color color = SkyColor(hour); sky.color = color;
        // Exactly the sky hue is used, at a restrained strength to preserve painted detail at night.
        float darkness = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5, 9, hour)) + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(17, 22, hour));
        float strength = Mathf.Lerp(.16f, .56f, Mathf.Clamp01(darkness));
        night.color = Color.Lerp(Color.white, color, strength);
        bool day = hour >= 6 && hour < 20;
        Sun.gameObject.SetActive(day); Moon.gameObject.SetActive(!day);
        float progress = day ? (hour - 6) / 14 : Mathf.Repeat(hour - 20, 24) / 10;
        var body = day ? Sun.rectTransform : Moon.rectTransform;
        body.anchoredPosition = new Vector2(Mathf.Lerp(-160, 1910, progress), -(300 - Mathf.Sin(progress * Mathf.PI) * 255));
    }

    public void Play(AudioClip clip) { if (clip && effects) effects.PlayOneShot(clip, session.Settings.effects); }

    void LateUpdate()
    {
        if (!world || !controller) return;
        float target = controller.Current == FishingController.State.Minigame ? 1 : 0;
        zoom = Mathf.MoveTowards(zoom, target, Time.unscaledDeltaTime * 1.8f);
        world.localScale = Vector3.one * Mathf.Lerp(1, 1.1f, zoom);
        world.anchoredPosition = new Vector2(960, -540) + new Vector2(-30, 0) * zoom;
        Vector2 mouse = Mouse.current != null ? Mouse.current.position.ReadValue() / new Vector2(Screen.width, Screen.height) - Vector2.one * .5f : Vector2.zero;
        float parallax = zoom;
        shore.rectTransform.anchoredPosition = new Vector2(-100 + mouse.x * 10 * parallax, -235 + mouse.y * 5 * parallax);
        cloudLayer.anchoredPosition = new Vector2(mouse.x * 5 * parallax, mouse.y * 3 * parallax);
        float dt = session.Playing && !session.Paused ? Time.deltaTime : 0;
        for (int i = 0; i < Clouds.Length; i++)
        {
            var pos = Clouds[i].anchoredPosition;
            pos.x += session.catalog.cloudSpeeds[i % 3] * dt;
            if (pos.x > 2150) pos.x = -Clouds[i].sizeDelta.x - 240;
            Clouds[i].anchoredPosition = pos;
        }
        WaterOffset = Mathf.Repeat(WaterOffset + session.catalog.waterSpeed * dt, WaterWidth);
        water.rectTransform.anchoredPosition = new Vector2(WaterOffset, 0);
        waterCopy.rectTransform.anchoredPosition = new Vector2(WaterOffset + WaterWidth, 0);
        leftWater.anchoredPosition = new Vector2(WaterOffset - WaterWidth, 0);
        bobberPhase += dt * 2.8f;
        bobber.anchoredPosition = new Vector2(session.catalog.bobberPosition.x, -session.catalog.bobberPosition.y + Mathf.Sin(bobberPhase) * 4);
        bool cast = controller.Current != FishingController.State.Idle;
        rod.sprite = cast ? session.catalog.rodCast : session.catalog.rodIdle;
        line.gameObject.SetActive(cast);
        if (cast)
        {
            // End of the painted line in fishing_rod_cast, extended to the separate floating bobber.
            Vector2 start = new Vector2(
                session.catalog.rodPosition.x + session.catalog.rodSize.x * session.catalog.rodTip.x,
                session.catalog.rodPosition.y + session.catalog.rodSize.y * session.catalog.rodTip.y);
            Vector2 end = new Vector2(1484, -bobber.anchoredPosition.y + 8);
            DrawLineSegment(line, start, end, 2.2f);
        }
        ApplyTime(session.Data != null ? session.Data.minute / 60 : 8);
        music.volume = session.Settings.music;
    }

    void DrawLineSegment(RectTransform target, Vector2 from, Vector2 to, float thickness)
    {
        Vector2 delta = to - from;
        target.anchoredPosition = new Vector2(from.x, -from.y);
        target.sizeDelta = new Vector2(delta.magnitude, thickness);
        target.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        target.gameObject.SetActive(true);
    }

    void OnDestroy() { if (multiplyMaterial) Destroy(multiplyMaterial); }
}
