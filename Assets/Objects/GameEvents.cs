using System;


/// Статическая шина событий. Никто не знает друг о друге — все общаются только через неё.
/// 3D-объекты только Raise. UI только слушает. StateMachine и слушает, и управляет.

public static class GameEvents
{
    // ── 3D → Все ────────────────────────────────────────────────────────────

    ///Мяч подобрали (началось перетаскивание).
    public static event Action OnBallPickedUp;

    ///Мяч отпустили, но примагничивания НЕ произошло.
    public static event Action OnBallReleased;

    ///Мяч примагнитился к маркеру высоты.
    public static event Action<float> OnBallSnapped;

    ///Мяч приземлился. Передаёт точное расчётное время (секунды).
    public static event Action<float> OnBallLanded;

    /// Тик таймера во время падения. Передаёт прошедшее время (секунды).
    public static event Action<float> OnTimerTick;

    // ── UI → Все ────────────────────────────────────────────────────────────

    /// Игрок нажал кнопку запуска. Инициатор — GameUIController.
    public static event Action OnLaunchRequested;

    // ── Эксперимент ──────────────────────────────────────────────────────────

    /// Срабатывает когда ExperimentFlowController принял и записал новый замер.
    /// TableManager слушает именно это — не сырые события мяча.

    public static event Action<MeasurementDTO> OnExperimentAdded;
 
    // ── Raise-методы ────────────────────────────────────────────────────────
    public static void RaiseBallPickedUp()                    => OnBallPickedUp?.Invoke();
    public static void RaiseBallReleased()                    => OnBallReleased?.Invoke();
    public static void RaiseBallSnapped(float h)              => OnBallSnapped?.Invoke(h);
    public static void RaiseBallLanded(float t)               => OnBallLanded?.Invoke(t);
    public static void RaiseTimerTick(float t)                => OnTimerTick?.Invoke(t);
    public static void RaiseLaunchRequested()                 => OnLaunchRequested?.Invoke();
    public static void RaiseExperimentAdded(MeasurementDTO m) => OnExperimentAdded?.Invoke(m);
}