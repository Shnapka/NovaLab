using UnityEngine;

/// <summary>
/// Центральный мозг сцены.
/// Управляет всеми состояниями мяча:
/// - обычное состояние,
/// - перетаскивание,
/// - примагничивание,
/// - падение.
///
/// Слушает события из GameEvents
/// и переключает состояния.
///
/// Не содержит UI.
/// </summary>
public class BallStateMachine : MonoBehaviour
{
    // ─────────────────────────────────────────────
    // СОСТОЯНИЯ МЯЧА
    // ─────────────────────────────────────────────
    
    public enum BallState
    {
        Idle,      // Мяч ничего не делает
        Dragging,  // Игрок тащит мяч
        Snapped,   // Мяч примагничен к высоте
        Falling    // Мяч падает
    }

    
    // ─────────────────────────────────────────────
    // ОТЛАДКА
    // ─────────────────────────────────────────────

    [Header("Отладка")]

    // Показывать ли переходы состояний в Console
    [SerializeField] private bool logTransitions = false;


    // ─────────────────────────────────────────────
    // ССЫЛКИ НА КОМПОНЕНТЫ
    // ─────────────────────────────────────────────

    // Скрипт управления перетаскиванием
    private BallController dragger;

    // Скрипт физики падения
    private BallPhysicsController physics;


    // ─────────────────────────────────────────────
    // ТЕКУЩЕЕ СОСТОЯНИЕ
    // ─────────────────────────────────────────────

    // Текущее состояние машины
    private BallState current = BallState.Idle;

    // Высота, к которой примагнитился мяч
    private float snappedHeight;

    // Публичный доступ только для чтения
    public BallState Current => current;


    // ─────────────────────────────────────────────
    // AWAKE
    // Получаем ссылки на компоненты
    // ─────────────────────────────────────────────
    private void Awake()
    {
        // Получаем компонент перетаскивания
        dragger = GetComponent<BallController>();

        // Получаем компонент физики
        physics = GetComponent<BallPhysicsController>();
    }


    // ─────────────────────────────────────────────
    // START
    // Подписываемся на события
    // ─────────────────────────────────────────────
    private void Start()
    {
        // Подписка на GameEvents
        SubscribeToEvents();

        // Принудительно задаём стартовое состояние
        EnterState(BallState.Idle);
    }


    // ─────────────────────────────────────────────
    // ON DESTROY
    // Отписка от событий
    // ─────────────────────────────────────────────
    private void OnDestroy()
    {
        UnsubscribeFromEvents();
    }


    // ─────────────────────────────────────────────
    // ПОДПИСКА НА СОБЫТИЯ
    // ─────────────────────────────────────────────

    /// <summary>
    /// Подписываемся на события системы.
    /// </summary>
    private void SubscribeToEvents()
    {
        GameEvents.OnBallPickedUp    += HandleBallPickedUp;
        GameEvents.OnBallReleased    += HandleBallReleased;
        GameEvents.OnBallSnapped     += HandleBallSnapped;
        GameEvents.OnLaunchRequested += HandleLaunchRequested;
        GameEvents.OnBallLanded      += HandleBallLanded;
    }


    /// <summary>
    /// Отписываемся от событий,
    /// чтобы избежать утечек памяти.
    /// </summary>
    private void UnsubscribeFromEvents()
    {
        GameEvents.OnBallPickedUp    -= HandleBallPickedUp;
        GameEvents.OnBallReleased    -= HandleBallReleased;
        GameEvents.OnBallSnapped     -= HandleBallSnapped;
        GameEvents.OnLaunchRequested -= HandleLaunchRequested;
        GameEvents.OnBallLanded      -= HandleBallLanded;
    }


    // ─────────────────────────────────────────────
    // ПЕРЕКЛЮЧЕНИЕ СОСТОЯНИЙ
    // ─────────────────────────────────────────────

    /// <summary>
    /// Выполняет переход между состояниями.
    /// </summary>
    private void TransitionTo(BallState next)
    {
        // Вывод переходов в Console
        if (logTransitions)
            Debug.Log($"[StateMachine] {current} → {next}");

        // Выходим из старого состояния
        ExitState(current);

        // Меняем текущее состояние
        current = next;

        // Входим в новое состояние
        EnterState(current);
    }


    // ─────────────────────────────────────────────
    // ВХОД В СОСТОЯНИЕ
    // ─────────────────────────────────────────────

    /// <summary>
    /// Логика, выполняемая
    /// при входе в состояние.
    /// </summary>
    private void EnterState(BallState state)
    {
        switch (state)
        {
            // ───────────── IDLE ─────────────
            case BallState.Idle:

                // Включаем управление мышью
                dragger.SetInputEnabled(true);

                break;


            // ───────────── DRAGGING ─────────────
            case BallState.Dragging:

                // Игрок уже тащит мяч,
                // ничего дополнительно делать не нужно
                break;


            // ───────────── SNAPPED ─────────────
            case BallState.Snapped:

                // Мяч примагничен,
                // но игрок всё ещё может его схватить
                dragger.SetInputEnabled(true);

                break;


            // ───────────── FALLING ─────────────
            case BallState.Falling:

                // Запрещаем управление во время падения
                dragger.SetInputEnabled(false);

                // Запускаем физическое падение
                physics.Launch(snappedHeight);

                break;
        }
    }


    // ─────────────────────────────────────────────
    // ВЫХОД ИЗ СОСТОЯНИЯ
    // ─────────────────────────────────────────────

    /// <summary>
    /// Логика при выходе из состояния.
    /// Пока пусто, но сюда можно добавить:
    /// - очистку эффектов,
    /// - сброс переменных,
    /// - остановку анимаций.
    /// </summary>
    private void ExitState(BallState state)
    {

    }


    // ─────────────────────────────────────────────
    // ОБРАБОТЧИКИ СОБЫТИЙ
    // Они вызывают переходы состояний
    // ─────────────────────────────────────────────


    /// <summary>
    /// Игрок взял мяч.
    /// </summary>
    private void HandleBallPickedUp()
    {
        // Можно брать мяч только:
        // - из Idle
        // - из Snapped
        if (current == BallState.Idle ||
            current == BallState.Snapped)
        {
            TransitionTo(BallState.Dragging);
        }
    }


    /// <summary>
    /// Игрок отпустил мяч
    /// без примагничивания.
    /// </summary>
    private void HandleBallReleased()
    {
        // Если тащили мяч —
        // возвращаемся в Idle
        if (current == BallState.Dragging)
            TransitionTo(BallState.Idle);
    }


    /// <summary>
    /// Мяч примагнитился к высоте.
    /// </summary>
    private void HandleBallSnapped(float height)
    {
        // Примагничивание возможно
        // только во время перетаскивания
        if (current == BallState.Dragging)
        {
            // Запоминаем высоту
            snappedHeight = height;

            // Переходим в состояние Snapped
            TransitionTo(BallState.Snapped);
        }
    }


    /// <summary>
    /// Запрос на запуск падения.
    /// </summary>
    private void HandleLaunchRequested()
    {
        // Падение можно начать
        // только если мяч примагничен
        if (current == BallState.Snapped)
            TransitionTo(BallState.Falling);
    }


    /// <summary>
    /// Мяч закончил падение.
    /// </summary>
    private void HandleBallLanded(float _)
    {
        // После падения
        // возвращаемся в Idle
        if (current == BallState.Falling)
            TransitionTo(BallState.Idle);
    }
}