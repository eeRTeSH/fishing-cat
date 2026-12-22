using UnityEngine;

[CreateAssetMenu(menuName = "Fishing/Game Catalog")]
public class GameCatalog : ScriptableObject
{
    public FishData[] fish;
    [Header("Заменяемые спрайты сцены")]
    public Sprite sky;
    public Sprite distantShore;
    public Sprite water;
    public Sprite pier;
    public Sprite cat;
    public Sprite foreground;
    public Sprite bobber;
    public Sprite worm;
    public Sprite lure;
    public Sprite groundbait;
    public Sprite artificialBait;
    public Sprite grassFront;
    [Header("Авторская графика tsumi")]
    public Sprite[] clouds;
    public Sprite sun;
    public Sprite moon;
    public Sprite rodCast;
    public Sprite rodIdle;
    public Sprite window;
    public Sprite cell;
    public Sprite closeIcon;
    public Sprite menuIcon;
    public Sprite shopIcon;
    public Sprite inventoryIcon;
    public Sprite tasksIcon;
    public Font interfaceFont;
    public Material environmentMultiply;
    [Header("Движение окружения, пикселей в секунду")]
    public Vector3 cloudSpeeds = new Vector3(12, 19, 27);
    public float waterSpeed = 2;
    [Header("Положение объектов сцены, координаты от верхнего левого угла 1920×1080")]
    public Vector2 shorePosition = new Vector2(-100, 235);
    public Vector2 shoreSize = new Vector2(2120, 470);
    public Vector2 waterPosition = new Vector2(-200, 540);
    public Vector2 waterSize = new Vector2(2320, 650);
    public Vector2 pierPosition = new Vector2(-50, 835);
    public Vector2 pierSize = new Vector2(1240, 350);
    public Vector2 catPosition = new Vector2(150, 405);
    public Vector2 catSize = new Vector2(560, 560);
    public Vector2 grassFrontPosition = new Vector2(0, 760);
    public Vector2 grassFrontSize = new Vector2(1920, 320);
    public Vector2 rodPosition = new Vector2(530, 240);
    public Vector2 rodSize = new Vector2(1040, 712);
    [Tooltip("Точка кончика удочки внутри PNG, в долях ширины и высоты. (0,0) — левый верхний угол.")]
    // fishing_rod_cast.PNG contains transparent padding: the visible tip is about 72.5% across the file.
    public Vector2 rodTip = new Vector2(0.725f, 0.01f);
    public Vector2 bobberPosition = new Vector2(1460, 745);
    public Vector2 bobberSize = new Vector2(48, 65);
    [Header("Звук (необязательно)")]
    public AudioClip music;
    public AudioClip castSound;
    public AudioClip biteSound;
    public AudioClip catchSound;
    public AudioClip catCastSound;
    public AudioClip catCatchSound;
    public AudioClip uiClickSound;
    [Header("Настройка рыбалки")]
    public Vector2 noBaitWait = new Vector2(18, 30);
    public float biteWindow = 2;
    public FishData Find(string id) => System.Array.Find(fish, f => f != null && f.id == id);
}
