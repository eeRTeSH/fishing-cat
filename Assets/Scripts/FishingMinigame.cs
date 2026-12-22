using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Мини-игра как в Stardew Valley: держишь кнопку - зона поднимается, отпускаешь - падает.
// Пока рыба внутри зоны, шкала прогресса растёт; вне зоны - падает.
// Скрипт висит на объекте, который всегда активен, а включается и выключается дочерний panel.
public class FishingMinigame : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] GameObject panel;          // вся вертикальная полоса справа
    [SerializeField] RectTransform track;       // область, внутри которой двигаются зона и рыба
    [SerializeField] RectTransform zone;        // прямоугольник игрока, pivot (0.5, 0), якорь снизу
    [SerializeField] RectTransform fishIcon;    // иконка рыбы, pivot (0.5, 0.5), якорь снизу
    [SerializeField] Image progressFill;        // Image Type = Filled, Fill Method = Vertical

    [Header("Зона игрока")]
    [Tooltip("Доля высоты полосы. Улучшение удочки = больше зона")]
    [SerializeField, Range(0.1f, 0.5f)] float zoneSize = 0.25f;
    [SerializeField] float liftAcceleration = 3f;
    [SerializeField] float gravity = 2.5f;
    [SerializeField, Range(0f, 1f)] float bounce = 0.4f;

    [Header("Прогресс")]
    [SerializeField] float fillSpeed = 0.25f;
    [SerializeField] float drainSpeed = 0.15f;
    [SerializeField] float startProgress = 0.3f;

    public float ZoneSize { get => zoneSize; set => zoneSize = value; }

    // все позиции хранятся в долях высоты полосы: 0 - низ, 1 - верх
    float zonePos, zoneVel;
    float fishPos, fishTarget, fishTimer;
    float progress, difficulty;
    bool running;
    Action<bool> onEnd;
    FishingSession session;
    FishMovement movement;
    float catchRate, escapeRate;

    public void Configure(FishingSession session, GameObject panel, RectTransform track, RectTransform zone, RectTransform fishIcon, Image progressFill)
    {
        this.session = session; this.panel = panel; this.track = track; this.zone = zone; this.fishIcon = fishIcon; this.progressFill = progressFill;
        liftAcceleration = 1.8f; gravity = 1.5f; bounce = 0.15f;
        zoneSize = 0.3f; fillSpeed = 0.22f; drainSpeed = 0.09f; startProgress = 0.4f;
    }

    public void Cancel() { running = false; onEnd = null; if (panel) panel.SetActive(false); }

    void Start() { if (panel) panel.SetActive(false); }

    public void Begin(FishData fish, Action<bool> onEnd)
    {
        this.onEnd = onEnd;
        difficulty = fish.difficulty;
        movement = fish.movement;
        catchRate = movement == FishMovement.Sterlet ? fillSpeed * .75f : fillSpeed;
        escapeRate = movement == FishMovement.Sterlet ? drainSpeed * 1.65f : drainSpeed;

        if (fish.icon && fishIcon.TryGetComponent(out Image img))
            img.sprite = fish.icon;

        zonePos = 0f;
        zoneVel = 0f;
        fishPos = fishTarget = 0.5f;
        fishTimer = 0f;
        progress = startProgress;

        running = true;
        panel.SetActive(true);
        UpdateVisuals();
    }

    void Update()
    {
        if (!running || (session != null && session.Paused)) return;
        float dt = Time.deltaTime;

        MoveZone(dt);
        MoveFish(dt);

        bool inside = fishPos >= zonePos && fishPos <= zonePos + zoneSize;
        progress = Mathf.Clamp01(progress + (inside ? catchRate : -escapeRate) * dt);

        UpdateVisuals();

        if (progress >= 1f) Finish(true);
        else if (progress <= 0f) Finish(false);
    }

    void MoveZone(float dt)
    {
        bool holding = Pointer.current != null && Pointer.current.press.isPressed;
        zoneVel += (holding ? liftAcceleration : -gravity) * dt;
        zonePos += zoneVel * dt;

        float maxPos = 1f - zoneSize;
        if (zonePos < 0f) { zonePos = 0f; zoneVel = -zoneVel * bounce; }   // отскок от дна
        if (zonePos > maxPos) { zonePos = maxPos; zoneVel = 0f; }
    }

    void MoveFish(float dt)
    {
        // время от времени рыба выбирает новую точку; чем сложнее, тем чаще и дальше
        fishTimer -= dt;
        if (fishTimer <= 0f)
        {
            fishTimer = Mathf.Lerp(1.5f, 0.3f, difficulty) * UnityEngine.Random.Range(0.5f, 1.5f);
            float jump = Mathf.Lerp(0.2f, 0.8f, difficulty);
            fishTarget = Mathf.Clamp(fishPos + UnityEngine.Random.Range(-jump, jump), 0.05f, 0.95f);
            switch (movement)
            {
                case FishMovement.Calm: fishTimer = 1.8f; fishTarget = UnityEngine.Random.Range(0.15f, 0.75f); break;
                case FishMovement.SmallSteps: fishTimer = 0.65f; fishTarget = Mathf.Clamp(fishPos + UnityEngine.Random.Range(-0.15f, 0.15f), 0.1f, 0.9f); break;
                case FishMovement.Bottom: fishTarget = UnityEngine.Random.Range(0.08f, 0.5f); break;
                case FishMovement.Wide: fishTimer = 2; fishTarget = UnityEngine.Random.Range(0.1f, 0.9f); break;
                case FishMovement.DashPause: fishTimer = 2.3f; break;
                case FishMovement.Heavy: fishTimer = 2.8f; break;
                case FishMovement.Unpredictable: fishTimer = UnityEngine.Random.Range(0.6f, 1.8f); break;
                case FishMovement.Sterlet:
                    fishTimer = UnityEngine.Random.Range(.45f, .85f);
                    fishTarget = fishPos < .5f ? UnityEngine.Random.Range(.58f, .94f) : UnityEngine.Random.Range(.06f, .42f);
                    break;
            }
        }

        float speed = Mathf.Lerp(0.3f, 1.2f, difficulty);
        if (movement == FishMovement.Calm || movement == FishMovement.Bottom || movement == FishMovement.Heavy) speed *= 0.55f;
        if (movement == FishMovement.DashPause || movement == FishMovement.Bursts) speed *= 1.25f;
        fishPos = Mathf.MoveTowards(fishPos, fishTarget, speed * dt);
    }

    void UpdateVisuals()
    {
        float h = track.rect.height;
        zone.sizeDelta = new Vector2(zone.sizeDelta.x, zoneSize * h);
        zone.anchoredPosition = new Vector2(zone.anchoredPosition.x, Mathf.Round(zonePos * h));
        fishIcon.anchoredPosition = new Vector2(fishIcon.anchoredPosition.x, Mathf.Round(fishPos * h));
        progressFill.fillAmount = progress;
    }

    void Finish(bool caught)
    {
        running = false;
        panel.SetActive(false);
        onEnd?.Invoke(caught);
    }
}
