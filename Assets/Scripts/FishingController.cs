using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Основной цикл рыбалки: Idle -> Waiting -> Bite -> Minigame -> Idle
public class FishingController : MonoBehaviour
{
    public enum State { Idle, Waiting, Bite, Minigame }

    [Header("Ссылки")]
    [SerializeField] Animator catAnimator;      // можно оставить пустым на первом этапе
    [SerializeField] GameObject bobber;         // поплавок
    [SerializeField] GameObject exclamation;    // восклицательный знак над поплавком
    [SerializeField] FishingMinigame minigame;

    [Header("Какая рыба водится здесь")]
    [SerializeField] FishData[] fishPool;

    [Header("Тайминги, сек")]
    [SerializeField] float minWait = 2f;
    [SerializeField] float maxWait = 8f;
    [SerializeField] float biteWindow = 1f;     // сколько есть времени на подсечку

    public State Current { get; private set; } = State.Idle;

    FishData hookedFish;
    Coroutine routine;
    FishingSession session;
    RectTransform castArea;
    public event System.Action<State> StateChanged;

    public void Configure(FishingSession session, FishingMinigame game, GameObject floatObject, GameObject biteObject, RectTransform waterArea)
    {
        this.session = session; minigame = game; bobber = floatObject; exclamation = biteObject; castArea = waterArea;
        minWait = session.catalog.noBaitWait.x; maxWait = session.catalog.noBaitWait.y; biteWindow = session.catalog.biteWindow;
    }

    void SetState(State state) { Current = state; StateChanged?.Invoke(state); }
    public void Cancel() => ResetToIdle();

    void Start()
    {
        if (bobber) bobber.SetActive(false);
        if (exclamation) exclamation.SetActive(false);
    }

    void Update()
    {
        if (session != null && (!session.Playing || session.Paused)) return;
        if (!PressedThisFrame()) return;

        switch (Current)
        {
            case State.Idle:
                if (!castArea || RectTransformUtility.RectangleContainsScreenPoint(castArea, Pointer.current.position.ReadValue())) Cast();
                break;
            case State.Waiting: ResetToIdle(); break;   // вытащили удочку раньше времени
            case State.Bite: StartMinigame(); break;
        }
    }

    bool PressedThisFrame()
    {
        var pointer = Pointer.current;   // мышь и тач одновременно
        if (pointer == null || !pointer.press.wasPressedThisFrame) return false;

        // клик по кнопкам интерфейса или по открытому магазину не считается забросом
        return EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
    }

    void Cast()
    {
        SetState(State.Waiting);
        if (catAnimator) catAnimator.SetTrigger("Cast");
        bobber.SetActive(true);
        routine = StartCoroutine(WaitForBite());
    }

    IEnumerator WaitForBite()
    {
        float remaining = Random.Range(minWait, maxWait) * (session != null ? session.WaitMultiplier() : 1);
        while (remaining > 0)
        {
            if (session == null || !session.Paused) remaining -= Time.deltaTime;
            yield return null;
        }

        hookedFish = session != null ? session.PickFish() : PickFish();
        if (hookedFish == null) { routine = null; ResetToIdle(); yield break; }
        if (session != null) session.ConsumeBite();
        SetState(State.Bite);
        exclamation.SetActive(true);

        remaining = biteWindow;
        while (remaining > 0)
        {
            if (session == null || !session.Paused) remaining -= Time.deltaTime;
            yield return null;
        }

        // не успели подсечь - рыба ушла
        routine = null;
        ResetToIdle();
    }

    void StartMinigame()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;

        exclamation.SetActive(false);
        SetState(State.Minigame);
        minigame.Begin(hookedFish, OnMinigameEnd);
    }

    void OnMinigameEnd(bool caught)
    {
        if (caught)
        {
            if (session != null) session.Catch(hookedFish);
            else Debug.Log($"Поймана рыба: {hookedFish.displayName}");
        }
        else
        {
            Debug.Log("Рыба сорвалась");
        }

        ResetToIdle();
    }

    void ResetToIdle()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;

        SetState(State.Idle);
        if (minigame) minigame.Cancel();
        if (bobber) bobber.SetActive(false);
        if (exclamation) exclamation.SetActive(false);
    }

    // Случайная рыба с учётом веса: weight 30 попадается втрое чаще, чем weight 10
    FishData PickFish()
    {
        if (fishPool == null || fishPool.Length == 0) return null;
        int total = 0;
        foreach (var f in fishPool) total += f.weight;

        int roll = Random.Range(0, total);
        foreach (var f in fishPool)
        {
            if (roll < f.weight) return f;
            roll -= f.weight;
        }
        return fishPool[0];
    }
}
