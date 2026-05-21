using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

/// <summary>
/// Главный оркестратор эксперимента.
///
/// Отвечает за:
/// - сбор результатов,
/// - защиту от дубликатов,
/// - запуск графика,
/// - скрытие таблицы,
/// - отправку данных на сервер.
/// </summary>
public class ExperimentFlowController : MonoBehaviour
{
    // ─────────────────────────────────────────────
    // ССЫЛКИ НА ОБЪЕКТЫ
    // ─────────────────────────────────────────────

    [Header("Ссылки")]

    // Скрипт отправки данных на сервер
    [SerializeField] private NetworkManager networkManager;

    // Корневой объект таблицы
    // Нужен для скрытия через fade
    [SerializeField] private GameObject tableUIRoot;

    // Скрипт графика
    [SerializeField] private GraphUI graphUI;


    // ─────────────────────────────────────────────
    // НАСТРОЙКИ АНИМАЦИИ ТАБЛИЦЫ
    // ─────────────────────────────────────────────

    [Header("Анимация таблицы")]

    [Tooltip("Сколько секунд таблица остаётся после последнего результата")]
    [SerializeField] private float tablePauseDuration = 2f;

    [Tooltip("Длительность плавного исчезновения таблицы")]
    [SerializeField] private float tableFadeDuration = 0.3f;


    // ─────────────────────────────────────────────
    // СОСТОЯНИЕ ЭКСПЕРИМЕНТА
    // ─────────────────────────────────────────────

    // Список всех измерений эксперимента
    private readonly List<MeasurementDTO> data =
        new List<MeasurementDTO>();

    // Высота текущего броска
    private float pendingHeight;

    // Закончен ли эксперимент
    private bool finished = false;

    // CanvasGroup нужен для fade-анимации
    private CanvasGroup tableCanvasGroup;


    // ─────────────────────────────────────────────
    // AWAKE
    // Инициализация компонентов
    // ─────────────────────────────────────────────
    private void Awake()
    {
        // Получаем CanvasGroup у таблицы
        tableCanvasGroup =
            tableUIRoot.GetComponent<CanvasGroup>();

        // Если CanvasGroup отсутствует —
        // добавляем автоматически
        if (tableCanvasGroup == null)
            tableCanvasGroup =
                tableUIRoot.AddComponent<CanvasGroup>();
    }


    // ─────────────────────────────────────────────
    // ON ENABLE
    // Подписка на события
    // ─────────────────────────────────────────────
    private void OnEnable()
    {
        // Событие примагничивания мяча
        GameEvents.OnBallSnapped += OnSnapped;

        // Событие завершения падения
        GameEvents.OnBallLanded += OnLanded;
    }


    // ─────────────────────────────────────────────
    // ON DISABLE
    // Отписка от событий
    // ─────────────────────────────────────────────
    private void OnDisable()
    {
        GameEvents.OnBallSnapped -= OnSnapped;
        GameEvents.OnBallLanded -= OnLanded;
    }


    // ─────────────────────────────────────────────
    // ОБРАБОТЧИКИ СОБЫТИЙ
    // ─────────────────────────────────────────────

    /// <summary>
    /// Сохраняем высоту,
    /// на которой мяч был зафиксирован.
    /// </summary>
    private void OnSnapped(float h)
    {
        pendingHeight = h;
    }


    /// <summary>
    /// Вызывается когда мяч приземлился.
    /// Сохраняем измерение.
    /// </summary>
    private void OnLanded(float t)
    {
        // Если эксперимент уже завершён —
        // ничего не делаем
        if (finished)
            return;


        // ───────────── ПРОВЕРКА ДУБЛИКАТОВ ─────────────
        
        // Проверяем:
        // есть ли уже запись с такой высотой
        if (data.Exists(
            m => Mathf.Approximately(
                m.height_meters,
                pendingHeight)))
        {
            Debug.Log(
                $"[Experiment] Высота {pendingHeight:F1} м уже записана — пропускаем"
            );

            return;
        }


        // ───────────── СОЗДАНИЕ ИЗМЕРЕНИЯ ─────────────

        // Создаём новый объект измерения
        var measurement = new MeasurementDTO
        {
            // Высота броска
            height_meters = pendingHeight,

            // Время падения
            time_seconds = t
        };


        // ───────────── СОХРАНЕНИЕ ─────────────

        // Добавляем в список эксперимента
        data.Add(measurement);


        // ───────────── ОБНОВЛЕНИЕ ТАБЛИЦЫ ─────────────

        // Отправляем событие:
        // TableManager сам создаст строку
        GameEvents.RaiseExperimentAdded(measurement);


        // ───────────── ПРОВЕРКА ЗАВЕРШЕНИЯ ─────────────

        // После 3 измерений
        // завершаем эксперимент
        if (data.Count >= 3)
        {
            finished = true;

            // Запускаем финальную последовательность
            StartCoroutine(FinishExperiment());
        }
    }


    // ─────────────────────────────────────────────
    // ФИНАЛ ЭКСПЕРИМЕНТА
    // ─────────────────────────────────────────────

    /// <summary>
    /// Последовательность завершения:
    /// 1. Пауза
    /// 2. Исчезновение таблицы
    /// 3. Появление графика
    /// 4. Отправка данных
    /// </summary>
    private IEnumerator FinishExperiment()
    {
        // Даём игроку увидеть
        // последнюю строку таблицы
        yield return new WaitForSeconds(tablePauseDuration);

        // Плавно скрываем таблицу

        tableCanvasGroup
            .DOFade(0f, tableFadeDuration)
            .SetEase(Ease.InQuad)
            .OnComplete(() =>
            {
                // Полностью отключаем объект
                tableUIRoot.SetActive(false);
            });

        // Ждём окончания fade
        yield return new WaitForSeconds(
            tableFadeDuration + 0.15f
        );

        // Показываем график

        graphUI.gameObject.SetActive(true);


        // Иначе rect.width может быть 0
        // и график сломается
        yield return null;


        // Рисуем график с анимацией

        graphUI.Draw(data);


        // Ждём завершения анимации графика
        yield return new WaitForSeconds(1.5f);


        // Формируем DTO для отправки

        var dto = new ExperimentDTO
        {
            // ID пользователя
            student_id = "candidate_test",

            // Статус эксперимента
            experiment_status = "completed",

            // Все измерения
            measurements = data.ToArray()
        };


        // Отправляем эксперимент на сервер

        yield return networkManager.SendExperiment(dto);
    }
}