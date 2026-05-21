using UnityEngine;
using DG.Tweening;

/// <summary>
/// Отвечает ТОЛЬКО за симуляцию падения мяча.
/// Не знает об UI и не вызывает ничего на BallController напрямую.
/// Передаёт результаты через GameEvents.
/// </summary>
public class BallPhysicsController : MonoBehaviour
{
    [Header("Физика")]
    [Tooltip("Ускорение свободного падения (g)")]
    [SerializeField] private float gravity = 9.81f;

    [Tooltip("Y-координата земли")]
    [SerializeField] private float groundY = 0f;

    [Tooltip("Коэффициент замедления времени (0.3 = замедление в ~3 раза)")]
    [SerializeField] private float slowMotionFactor = 0.3f;

    // ── Состояние ────────────────────────────────────────────────────────────
    private float calculatedTime;
    private float elapsedTime;
    private bool  timerRunning;

    // ── Update: тик таймера ──────────────────────────────────────────────────
    private void Update()
    {
        if (!timerRunning) return;

        elapsedTime += Time.unscaledDeltaTime;
        GameEvents.RaiseTimerTick(elapsedTime); // UI сам решит, как отобразить
    }

    // ── Публичный API ────────────────────────────────────────────────────────

    /// Запускает мяч в падение с указанной высоты.
    /// Вызывается из BallStateMachine при входе в состояние Falling.

    public void Launch(float fromHeight)
    {
        float h = fromHeight - groundY;
        if (h <= 0.1f) return;

        // Формула свободного падения: t = sqrt(2h / g)
        calculatedTime = Mathf.Sqrt(2f * h / gravity);
        elapsedTime    = 0f;
        timerRunning   = true;

        Time.timeScale      = slowMotionFactor;
        Time.fixedDeltaTime = 0.02f * Time.timeScale; // синхронизируем физический шаг

        // SetUpdate(Normal, true) — анимация работает в реальном времени,
        // игнорируя замедление timeScale, и длится ровно calculatedTime секунд
        transform.DOMoveY(groundY, calculatedTime)
                 .SetEase(Ease.InQuad)
                 .SetUpdate(UpdateType.Normal, true)
                 .OnComplete(OnLanded);
    }

    // ── Приватные методы ─────────────────────────────────────────────────────
    private void OnLanded()
    {
        timerRunning        = false;
        Time.timeScale      = 1f;
        Time.fixedDeltaTime = 0.02f;

        GameEvents.RaiseBallLanded(calculatedTime); // передаём точное время, не elapsed
    }
}