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
    [Header("Звук (необязательно)")]
    public AudioClip music;
    public AudioClip castSound;
    public AudioClip biteSound;
    public AudioClip catchSound;
    [Header("Настройка рыбалки")]
    public Vector2 noBaitWait = new Vector2(18, 30);
    public float biteWindow = 2;
    public FishData Find(string id) => System.Array.Find(fish, f => f != null && f.id == id);
}
