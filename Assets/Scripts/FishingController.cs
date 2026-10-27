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

    void Start()
    {
        bobber.SetActive(false);
        exclamation.SetActive(false);
    }

    void Update()
    {
        if (!PressedThisFrame()) return;

        switch (Current)
        {
            case State.Idle: Cast(); break;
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
        Current = State.Waiting;
        if (catAnimator) catAnimator.SetTrigger("Cast");
        bobber.SetActive(true);
        routine = StartCoroutine(WaitForBite());
    }

    IEnumerator WaitForBite()
    {
        yield return new WaitForSeconds(Random.Range(minWait, maxWait));

        hookedFish = PickFish();
        Current = State.Bite;
        exclamation.SetActive(true);

        yield return new WaitForSeconds(biteWindow);

        // не успели подсечь - рыба ушла
        routine = null;
        ResetToIdle();
    }

    void StartMinigame()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;

        exclamation.SetActive(false);
        Current = State.Minigame;
        minigame.Begin(hookedFish, OnMinigameEnd);
    }

    void OnMinigameEnd(bool caught)
    {
        if (caught)
            Debug.Log($"Поймана рыба: {hookedFish.displayName}");   // позже здесь будет inventory.Add
        else
            Debug.Log("Рыба сорвалась");

        ResetToIdle();
    }

    void ResetToIdle()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;

        Current = State.Idle;
        bobber.SetActive(false);
        exclamation.SetActive(false);
    }

    // Случайная рыба с учётом веса: weight 30 попадается втрое чаще, чем weight 10
    FishData PickFish()
    {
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
