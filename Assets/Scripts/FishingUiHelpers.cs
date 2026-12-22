using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class FishingHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public string caption;
    public FishingInterface owner;
    public void OnPointerEnter(PointerEventData eventData) => owner.ShowTooltip(caption);
    public void OnPointerExit(PointerEventData eventData) => owner.ShowTooltip(null);
    void OnDisable() { if (owner) owner.ShowTooltip(null); }
}

public static class FishingUi
{
    public static Font Font;
    public static GameCatalog Catalog;
    public static readonly Color Ink = new Color(0.19f, 0.23f, 0.23f);
    public static readonly Color Paper = new Color(0.98f, 0.94f, 0.83f);
    public static readonly Color Green = new Color(0.37f, 0.55f, 0.44f);

    public static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>(); rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(width, height);
        return rt;
    }

    public static Image Box(string name, Transform parent, float x, float y, float w, float h, Color color, bool blocks = false)
    {
        var img = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
        img.color = color; img.raycastTarget = blocks; return img;
    }

    public static Text Label(Transform parent, string caption, float x, float y, float w, float h, int size = 25, TextAnchor align = TextAnchor.MiddleLeft)
    {
        var text = Rect("Text", parent, x, y, w, h).gameObject.AddComponent<Text>();
        text.font = Font; text.text = caption; text.fontSize = size; text.color = Ink;
        text.fontStyle = FontStyle.Normal;
        text.resizeTextForBestFit = false;
        text.alignment = align; text.raycastTarget = false; text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }

    public static Button Button(Transform parent, string caption, float x, float y, float w, float h, UnityEngine.Events.UnityAction click)
    {
        var image = Surface(caption, parent, x, y, w, h);
        if (caption == "×" && Catalog && Catalog.closeIcon)
        {
            image.sprite = Catalog.closeIcon; image.type = Image.Type.Simple; image.preserveAspect = true;
        }
        var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var colors = button.colors; colors.highlightedColor = new Color(0.86f, 0.93f, 0.81f); colors.pressedColor = new Color(0.72f, 0.83f, 0.69f); colors.disabledColor = new Color(0.65f, 0.65f, 0.65f); button.colors = colors;
        if (click != null) button.onClick.AddListener(click);
        if (caption != "×" || !Catalog || !Catalog.closeIcon)
            Label(image.transform, caption, 8, 0, w - 16, h, 24, TextAnchor.MiddleCenter);
        return button;
    }

    public static Image Surface(string name, Transform parent, float x, float y, float w, float h, bool blocks = true, bool slot = false)
    {
        var sprite = Catalog ? (slot ? Catalog.cell : Catalog.window) : null;
        var image = Box(name, parent, x, y, w, h, sprite ? Color.white : Paper, blocks);
        image.sprite = sprite;
        image.type = slot ? Image.Type.Simple : Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = slot ? 1 : 16;
        return image;
    }

    public static Button IconButton(Transform parent, string caption, Sprite sprite, float x, float y, UnityEngine.Events.UnityAction click)
    {
        var image = Icon(parent, sprite, x, y, 95, 95);
        image.name = caption; image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        button.onClick.AddListener(click);
        var colors = button.colors; colors.highlightedColor = new Color(1, .9f, .75f); button.colors = colors;
        return button;
    }

    public static Image Icon(Transform parent, Sprite sprite, float x, float y, float w, float h, Color? color = null)
    {
        var image = Box("Sprite", parent, x, y, w, h, color ?? Color.white);
        image.sprite = sprite; image.preserveAspect = true; return image;
    }
}
