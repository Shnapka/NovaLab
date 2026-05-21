using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;
 
/// <summary>
/// Отвечает ТОЛЬКО за перетаскивание мяча мышью.
/// Также содержит:
/// - примагничивание к высотам,
/// - эффекты дыма,
/// - эффект удара о пол,
/// - отслеживание скорости падения.
/// </summary>
public class BallController : MonoBehaviour
{
    // ─────────────────────────────────────────────
    // НАСТРОЙКИ ПРИМАГНИЧИВАНИЯ
    // ─────────────────────────────────────────────
    
    [Header("Настройки магнита")]

    [Tooltip("Радиус (в метрах), при входе в который мяч примагничивается")]
    [SerializeField] private float snapDistance = 0.4f;
 
    [Tooltip("Время плавного примагничивания (в секундах)")]
    [SerializeField] private float snapDuration = 0.25f;
 
 
    // ─────────────────────────────────────────────
    // НАСТРОЙКИ RAYCAST
    // ─────────────────────────────────────────────

    [Header("Рейкаст")]

    [Tooltip("Слой, на котором находится ТОЛЬКО мяч")]
    [SerializeField] private LayerMask ballLayer;
 
 
    // ─────────────────────────────────────────────
    // ОГРАНИЧЕНИЯ ДВИЖЕНИЯ
    // ─────────────────────────────────────────────

    [Header("Ограничения")]

    [Tooltip("Y-координата пола")]
    [SerializeField] private float floorY = 0f;
 
 
    // ─────────────────────────────────────────────
    // ССЫЛКИ НА ДРУГИЕ ОБЪЕКТЫ
    // ─────────────────────────────────────────────

    [Header("Ссылки")]
    [SerializeField] private HeightScaleGenerator scaleGenerator;
 
 
    // ─────────────────────────────────────────────
    // ЭФФЕКТЫ (VFX)
    // ─────────────────────────────────────────────

    [Header("VFX")]

    [Tooltip("Дочерний Particle System дыма")]
    [SerializeField] private ParticleSystem smokeEffect;
 
    [Tooltip("Prefab эффекта удара — спавнится в точке касания пола")]
    [SerializeField] private GameObject impactEffectPrefab;
 
    [Tooltip("Минимальная скорость падения для запуска дыма")]
    [SerializeField] private float minVelocityForFX = 2f;


    // ─────────────────────────────────────────────
    // ВНУТРЕННИЕ ПЕРЕМЕННЫЕ
    // ─────────────────────────────────────────────

    // Главная камера сцены
    private Camera mainCamera;

    // Флаг: тащим ли сейчас мяч
    private bool isDragging;

    // Можно ли вообще управлять мячом
    private bool inputEnabled = true;

    // Смещение между курсором и мячом
    private float offsetPercentY;

    // Z-координата для ScreenToWorldPoint
    private float zCoord;

    // Минимальная высота (пол)
    private float minY;

    // Tween для плавного примагничивания
    private Tween snapTween;

    // Кэш высот шкалы
    private float[] cachedHeights;
 
 
    // ─────────────────────────────────────────────
    // ПЕРЕМЕННЫЕ ДЛЯ СКОРОСТИ И ПАДЕНИЯ
    // ─────────────────────────────────────────────

    // Y-позиция на прошлом кадре
    private float prevY;

    // Текущая скорость движения
    private float currentSpeed;

    // Падал ли объект на прошлом кадре
    private bool wasFalling;
 

    // ─────────────────────────────────────────────
    // START
    // Инициализация при запуске сцены
    // ─────────────────────────────────────────────
    private void Start()
    {
        // Получаем главную камеру
        mainCamera = Camera.main;
 
        // Если ссылка на шкалу не задана — ищем автоматически
        if (scaleGenerator == null)
            scaleGenerator = Object.FindFirstObjectByType<HeightScaleGenerator>();
 
        // Запоминаем минимальную высоту
        minY = floorY;

        // Начальная позиция по Y
        prevY = transform.position.y;
 
        // Загружаем все высоты шкалы
        RefreshHeightsCache();
    }
 
 
    // ─────────────────────────────────────────────
    // ПУБЛИЧНЫЙ API
    // Методы, доступные из других скриптов
    // ─────────────────────────────────────────────

    /// <summary>
    /// Включение/выключение управления мышью.
    /// </summary>
    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;

        // Если управление выключили —
        // прекращаем перетаскивание
        if (!enabled)
            isDragging = false;
    }
 
 
    /// <summary>
    /// Обновляет список высот,
    /// к которым может примагничиваться мяч.
    /// </summary>
    public void RefreshHeightsCache()
    {
        if (scaleGenerator == null) return;

        // Получаем массив высот
        cachedHeights = scaleGenerator.GetTargetHeights();

        // Сортируем для более быстрого поиска
        if (cachedHeights != null)
            System.Array.Sort(cachedHeights);
    }
 

    // ─────────────────────────────────────────────
    // UPDATE
    // Выполняется каждый кадр
    // ─────────────────────────────────────────────
    private void Update()
    {
        // Отслеживаем скорость и эффекты
        TrackVelocityAndFX();
 
        // Если управление отключено —
        // выходим
        if (!inputEnabled) return;

        // Обрабатываем ввод мыши
        HandleInput();
    }
 
 
    // ─────────────────────────────────────────────
    // ОТСЛЕЖИВАНИЕ СКОРОСТИ И ЭФФЕКТОВ
    // ─────────────────────────────────────────────

    /// <summary>
    /// Считает скорость мяча,
    /// включает дым при падении
    /// и создаёт эффект удара.
    /// </summary>
    private void TrackVelocityAndFX()
    {
        // Текущая высота мяча
        float currentY = transform.position.y;

        // Скорость = изменение позиции / время кадра
        currentSpeed = Mathf.Abs(currentY - prevY) / Time.deltaTime;

        // Проверяем, падает ли мяч вниз
        bool isFalling = (currentY < prevY) && !isDragging;
 
        // ───────────── ДЫМ ─────────────
        if (smokeEffect != null)
        {
            // Включаем дым при быстром падении
            if (isFalling &&
                currentSpeed > minVelocityForFX &&
                !smokeEffect.isPlaying)
            {
                smokeEffect.Play();
            }

            // Останавливаем дым
            else if ((!isFalling ||
                     currentSpeed <= minVelocityForFX) &&
                     smokeEffect.isPlaying)
            {
                smokeEffect.Stop();
            }
        }
 
        // ───────────── УДАР О ПОЛ ─────────────
        
        // Было падение → резко остановился
        bool justHitGround =
            wasFalling &&
            !isFalling &&
            currentSpeed < 0.1f;

        // Создаём эффект удара
        if (justHitGround && currentSpeed < 0.1f)
            SpawnImpactEffect();
 
        // Сохраняем данные прошлого кадра
        wasFalling = isFalling;
        prevY = currentY;
    }
 
 
    // ─────────────────────────────────────────────
    // СОЗДАНИЕ ЭФФЕКТА УДАРА
    // ─────────────────────────────────────────────
    private void SpawnImpactEffect()
    {
        // Если префаба нет — ничего не делаем
        if (impactEffectPrefab == null) return;
 
        // Позиция появления эффекта
        Vector3 spawnPos =
            new Vector3(
                transform.position.x,
                floorY + 0.01f,
                transform.position.z
            );

        // Создаём эффект
        GameObject fx =
            Instantiate(
                impactEffectPrefab,
                spawnPos,
                Quaternion.identity
            );

        // Удаляем через 2 секунды
        Destroy(fx, 2f);
    }
 
 
    // ─────────────────────────────────────────────
    // ОБРАБОТКА МЫШИ
    // ─────────────────────────────────────────────
    private void HandleInput()
    {
        var mouse = Mouse.current;

        // Если мыши нет — выходим
        if (mouse == null) return;
 
        // ───────────── НАЖАТИЕ ─────────────
        if (mouse.leftButton.wasPressedThisFrame)
        {
            TryStartDragging(mouse.position.ReadValue());
            return;
        }
 
        // Если не тащим — выходим
        if (!isDragging) return;
 
        // ───────────── ПЕРЕТАСКИВАНИЕ ─────────────
        if (mouse.leftButton.isPressed)
        {
            // Вычисляем новую высоту
            float targetY = Mathf.Max(
                GetWorldY(mouse.position.ReadValue()) + offsetPercentY,
                minY
            );
 
            // Двигаем только по Y
            var pos = transform.position;
            pos.y = targetY;
            transform.position = pos;
        }
 
        // ───────────── ОТПУСКАНИЕ ─────────────
        if (mouse.leftButton.wasReleasedThisFrame)
            EndDragging();
    }
 
 
    // ─────────────────────────────────────────────
    // НАЧАЛО ПЕРЕТАСКИВАНИЯ
    // ─────────────────────────────────────────────
    private void TryStartDragging(Vector2 screenPos)
    {
        // Луч из камеры в курсор
        var ray = mainCamera.ScreenPointToRay(screenPos);

        // Проверяем попадание по мячу
        if (!Physics.Raycast(ray, out RaycastHit hit, 100f, ballLayer))
            return;

        // Проверяем, что попали именно в этот объект
        if (hit.transform != transform)
            return;
 
        // Начинаем перетаскивание
        isDragging = true;

        // Останавливаем старый tween
        snapTween?.Kill();
 
        // Останавливаем дым
        if (smokeEffect != null && smokeEffect.isPlaying)
            smokeEffect.Stop();
 
        // Запоминаем глубину объекта
        zCoord =
            mainCamera.WorldToScreenPoint(transform.position).z;

        // Смещение между курсором и мячом
        offsetPercentY =
            transform.position.y - GetWorldY(screenPos);
 
        // Событие: мяч подняли
        GameEvents.RaiseBallPickedUp();
    }
 
 
    // ─────────────────────────────────────────────
    // КОНЕЦ ПЕРЕТАСКИВАНИЯ
    // ─────────────────────────────────────────────
    private void EndDragging()
    {
        isDragging = false;

        // Пробуем примагнитить
        TrySnap();
    }
 
 
    // ─────────────────────────────────────────────
    // ПРИМАГНИЧИВАНИЕ К ВЫСОТЕ
    // ─────────────────────────────────────────────
    private void TrySnap()
    {
        // Если высот нет —
        // просто отпускаем мяч
        if (cachedHeights == null || cachedHeights.Length == 0)
        {
            GameEvents.RaiseBallReleased();
            return;
        }
 
        // Текущая высота мяча
        float currentY = transform.position.y;

        // Пока считаем первую высоту ближайшей
        float closestH = cachedHeights[0];

        // Минимальная дистанция
        float minDist = Mathf.Abs(currentY - closestH);

        // Нашли ли точку примагничивания
        bool foundSnap = minDist <= snapDistance;
 
        // Ищем ближайшую высоту
        for (int i = 1; i < cachedHeights.Length; i++)
        {
            float d = Mathf.Abs(currentY - cachedHeights[i]);

            if (d < minDist)
            {
                minDist = d;
                closestH = cachedHeights[i];

                // Проверяем дистанцию примагничивания
                foundSnap = d <= snapDistance;
            }
            else
            {
                // Массив отсортирован —
                // можно остановиться
                break;
            }
        }
 
        // ───────────── ПРИМАГНИЧИВАНИЕ ─────────────
        if (foundSnap)
        {
            float target = closestH;

            // Плавно двигаем мяч
            snapTween =
                transform.DOMoveY(target, snapDuration)
                         .SetEase(Ease.OutQuad)
                         .OnComplete(() =>
                             GameEvents.RaiseBallSnapped(target));
        }
        else
        {
            // Просто отпускаем мяч
            GameEvents.RaiseBallReleased();
        }
    }
 
 
    // ─────────────────────────────────────────────
    // SCREEN → WORLD
    // Конвертация позиции мыши в мировую Y
    // ─────────────────────────────────────────────
    private float GetWorldY(Vector2 screenPos)
    {
        var p = new Vector3(screenPos.x, screenPos.y, zCoord);

        return mainCamera.ScreenToWorldPoint(p).y;
    }
}