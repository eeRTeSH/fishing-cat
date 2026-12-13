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
    float zoom;

    public void Build(RectTransform canvas)
    {
        world = Rect("Scenery", canvas, 0, 0, 1920, 1080);
        sky = Box("Sky", world, 0, 0, 1920, 1080, Color.white);
        sky.sprite = session.catalog.sky;
        shore = Box("Distant shore", world, -80, 175, 2080, 270, Color.white); shore.sprite = session.catalog.distantShore;
        water = Box("Water", world, 0, 400, 1920, 680, Color.white); water.sprite = session.catalog.water;
        pier = Rect("Pier", world, -50, 785, 1020, 295);
        var pierImage = pier.gameObject.AddComponent<Image>(); pierImage.sprite = session.catalog.pier; pierImage.raycastTarget = false;
        cat = Rect("Cat", world, 145, 410, 540, 540);
        var catImage = cat.gameObject.AddComponent<Image>(); catImage.sprite = session.catalog.cat; catImage.preserveAspect = true; catImage.raycastTarget = false;
        // Rod and line are UI geometry so their endpoints remain editable.
        Stroke(world, new Vector2(560, 810), new Vector2(1080, 255), 8, Ink);
        Stroke(world, new Vector2(1080, 255), new Vector2(1360, 690), 2, Ink);
        bobber = Rect("Bobber", world, 1330, 655, 60, 85);
        var floatImage = bobber.gameObject.AddComponent<Image>(); floatImage.sprite = session.catalog.bobber; floatImage.preserveAspect = true; floatImage.raycastTarget = false;
        bite = Label(world, "!", 1290, 515, 140, 150, 110, TextAnchor.MiddleCenter);
        foreground = Box("Foreground", world, 0, 760, 1920, 320, Color.white); foreground.sprite = session.catalog.foreground;
        night = Box("Time tint", canvas, 0, 0, 1920, 1080, Color.clear);
        music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.clip = session.catalog.music;
        effects = gameObject.AddComponent<AudioSource>();
        if (music.clip) music.Play();
    }

    static void Stroke(Transform parent, Vector2 from, Vector2 to, float thickness, Color color)
    {
        var delta = to - from;
        var line = Box("Rod / line", parent, from.x, from.y, delta.magnitude, thickness, color);
        line.rectTransform.pivot = new Vector2(0, 0.5f);
        line.rectTransform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }

    public void Play(AudioClip clip) { if (clip && effects) effects.PlayOneShot(clip, session.Settings.effects); }

    void Update()
    {
        if (!world || !controller) return;
        float target = controller.Current == FishingController.State.Minigame ? 1 : 0;
        zoom = Mathf.MoveTowards(zoom, target, Time.unscaledDeltaTime * 1.8f);
        world.localScale = Vector3.one * Mathf.Lerp(1, 1.12f, zoom);
        world.anchoredPosition = new Vector2(-105, 50) * zoom;
        Vector2 mouse = Mouse.current != null ? Mouse.current.position.ReadValue() / new Vector2(Screen.width, Screen.height) - Vector2.one * 0.5f : Vector2.zero;
        float parallax = session.Settings.parallax ? zoom : 0;
        shore.rectTransform.anchoredPosition = new Vector2(-80 + mouse.x * 10 * parallax, -175 + mouse.y * 5 * parallax);
        foreground.rectTransform.anchoredPosition = new Vector2(mouse.x * -28 * parallax, -760 - mouse.y * 14 * parallax);
        if (bobber.gameObject.activeSelf) bobber.anchoredPosition = new Vector2(1330, -655 + Mathf.Sin(Time.time * 2.8f) * 5);
        float hour = session.Data != null ? session.Data.minute / 60 : 8;
        Color tint;
        if (hour < 5 || hour >= 22) tint = new Color(0.06f, 0.12f, 0.28f, 0.62f);
        else if (hour < 7) tint = Color.Lerp(new Color(0.06f, 0.12f, 0.28f, 0.62f), new Color(1, 0.62f, 0.35f, 0.12f), (hour - 5) / 2);
        else if (hour < 9) tint = Color.Lerp(new Color(1, 0.62f, 0.35f, 0.12f), Color.clear, (hour - 7) / 2);
        else if (hour < 17) tint = Color.clear;
        else if (hour < 20) tint = Color.Lerp(Color.clear, new Color(0.7f, 0.3f, 0.15f, 0.28f), (hour - 17) / 3);
        else tint = Color.Lerp(new Color(0.7f, 0.3f, 0.15f, 0.28f), new Color(0.06f, 0.12f, 0.28f, 0.62f), (hour - 20) / 2);
        night.color = tint;
        music.volume = session.Settings.music;
    }
}
