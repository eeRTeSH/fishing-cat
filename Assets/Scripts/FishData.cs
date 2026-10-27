using UnityEngine;

// Описание одного вида рыбы. Создаётся через ПКМ в Project > Create > Fishing > Fish
[CreateAssetMenu(fileName = "Fish", menuName = "Fishing/Fish")]
public class FishData : ScriptableObject
{
    public string displayName;
    public Sprite icon;

    [Tooltip("0 - спокойная, 1 - очень вёрткая")]
    [Range(0f, 1f)] public float difficulty = 0.3f;

    public int sellPrice = 10;

    [Tooltip("Шанс клёва относительно других рыб в пуле")]
    public int weight = 10;
}
