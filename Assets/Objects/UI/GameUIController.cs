using UnityEngine;
using UnityEngine.UI;
using TMPro;


/// Отвечает ТОЛЬКО за UI: текст таймера и кнопку запуска.
/// Слушает GameEvents и реагирует на них изменением UI.

public class GameUIController : MonoBehaviour
{
    [Header("UI Элементы")]
    [SerializeField] private Button          launchButton;
    [SerializeField] private TextMeshProUGUI timeText;

    // ── Жизненный цикл ───────────────────────────────────────────────────────
    private void Start()
    {
        // Начальное состояние UI
        SetButtonVisible(false);
        SetTimeText(0f);

        // Кнопка сама себя не запускает — только сообщает об этом через событие
        if (launchButton != null)                                     
        launchButton.onClick.AddListener(GameEvents.RaiseLaunchRequested);

        SubscribeToEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeFromEvents();
    }

    //  Подписка на события ──────────────────────────────────────────────────
    private void SubscribeToEvents()
    {
        GameEvents.OnBallPickedUp += HandleBallPickedUp;
        GameEvents.OnBallReleased += HandleBallReleased;
        GameEvents.OnBallSnapped  += HandleBallSnapped;
        GameEvents.OnTimerTick    += HandleTimerTick;
        GameEvents.OnBallLanded   += HandleBallLanded;
    }

    private void UnsubscribeFromEvents()
    {
        GameEvents.OnBallPickedUp -= HandleBallPickedUp;
        GameEvents.OnBallReleased -= HandleBallReleased;
        GameEvents.OnBallSnapped  -= HandleBallSnapped;
        GameEvents.OnTimerTick    -= HandleTimerTick;
        GameEvents.OnBallLanded   -= HandleBallLanded;
    }

    //  Обработчики событий ──────────────────────────────────────────────────

    private void HandleBallPickedUp()
    {
        SetButtonVisible(false);
        SetTimeText(0f);
    }

    private void HandleBallReleased()
    {
        SetButtonVisible(false);
    }

    private void HandleBallSnapped(float _)
    {
        // Высота нам не нужна — просто показываем кнопку
        SetButtonVisible(true);
    }

    private void HandleTimerTick(float elapsed)
    {
        if (timeText != null)
            timeText.text = elapsed.ToString("F3") + " с";
    }

    private void HandleBallLanded(float calculatedTime)
    {
        // Финальное значение — точное, без погрешности кадров
        if (timeText != null)
            timeText.text = calculatedTime.ToString("F3") + " с";
    }

    //  Вспомогательные методы ───────────────────────────────────────────────
    private void SetButtonVisible(bool visible)
    {
        if (launchButton != null)
            launchButton.gameObject.SetActive(visible);
    }

    private void SetTimeText(float seconds)
    {
        if (timeText != null)
            timeText.text = seconds.ToString("F3") + " с";
    }
}