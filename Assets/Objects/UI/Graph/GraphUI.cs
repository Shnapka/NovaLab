using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Главный контроллер графика.
/// Отвечает за: координаты, сетку, кривую, точки, анимацию, очистку.
/// Зависит от: GraphGlowFill, UILineGlow (вспомогательные отрисовщики).
/// </summary>
public class GraphUI : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // ИНСПЕКТОР — ССЫЛКИ
    // ─────────────────────────────────────────────────────────────

    [Header("Ссылки")]
    [SerializeField] private RectTransform graphContainer;  // Родительский контейнер всех UI-элементов графика
    [SerializeField] private TMP_FontAsset  labelFont;      // Шрифт подписей осей и точек

    // ─────────────────────────────────────────────────────────────
    // ИНСПЕКТОР — ЦВЕТА
    // ─────────────────────────────────────────────────────────────

    [Header("Цвета")]
    [SerializeField] private Color lineColor      = new Color(0.20f, 0.85f, 1f);        // Основная линия графика
    [SerializeField] private Color pointFillColor = new Color(0.12f, 0.55f, 1f);        // Заливка точки данных
    [SerializeField] private Color pointRimColor  = new Color(1f, 1f, 1f, 0.9f);        // Обводка точки данных
    [SerializeField] private Color gridColor      = new Color(1f, 1f, 1f, 0.08f);       // Вспомогательные линии сетки
    [SerializeField] private Color axisColor      = new Color(1f, 1f, 1f, 0.9f);        // Оси X и Y
    [SerializeField] private Color labelColor     = Color.white;                         // Текстовые подписи

    // ─────────────────────────────────────────────────────────────
    // ИНСПЕКТОР — РАЗМЕРЫ
    // ─────────────────────────────────────────────────────────────

    [Header("Размеры")]
    [SerializeField] private float pointRadius    = 11f;    // Радиус кружка точки данных
    [SerializeField] private float rimThickness   = 3f;     // Толщина обводки точки
    [SerializeField] private float lineThickness  = 4f;     // Толщина линии графика

    [Space]
    [SerializeField] private float padLeft   = 120f;        // Отступ слева  (место для подписей Y)
    [SerializeField] private float padRight  = 35f;         // Отступ справа
    [SerializeField] private float padTop    = 35f;         // Отступ сверху
    [SerializeField] private float padBottom = 120f;        // Отступ снизу (место для подписей X)

    [Space]
    [SerializeField] private int   gridLines    = 4;        // Количество делений на осях
    [SerializeField] private float labelFontSize = 22f;     // Базовый размер шрифта подписей

    // ─────────────────────────────────────────────────────────────
    // ИНСПЕКТОР — АНИМАЦИЯ
    // ─────────────────────────────────────────────────────────────

    [Header("Анимация")]
    [SerializeField] private float fadeDuration  = 0.35f;   // Длительность появления всего графика
    [SerializeField] private float pointStagger  = 0.18f;   // Задержка между появлением точек
    [SerializeField] private float pointDuration = 0.35f;   // Длительность анимации одной точки
    [SerializeField] private float lineDuration  = 0.25f;   // Длительность анимации одного сегмента линии

    // ─────────────────────────────────────────────────────────────
    // КОНСТАНТЫ
    // ─────────────────────────────────────────────────────────────

    private const int   SplineSubdivisions = 8;     // Число сегментов Catmull-Rom между соседними точками
    private const float InnerGlowSize      = 32f;   // Размер внутреннего свечения линии
    private const float OuterGlowSize      = 90f;   // Размер внешнего мягкого свечения линии
    private const float AxisWidth          = 4f;    // Толщина линий осей
    private const float GridWidth          = 1.5f;  // Толщина линий сетки
    private const int   HeightScaleMax     = 3;     // Максимальное значение на шкале высоты (фиксировано = 3 м)
    private const int   TimeSteps          = 4;     // Число делений на шкале времени

    // ─────────────────────────────────────────────────────────────
    // ВНУТРЕННЕЕ СОСТОЯНИЕ
    // ─────────────────────────────────────────────────────────────

    // Все созданные UI-объекты — хранятся для последующей очистки
    private readonly List<GameObject> elements = new();

    // CanvasGroup для fade-анимации всего графика
    private CanvasGroup canvasGroup;

    // Кэш спрайта круга — создаётся один раз и переиспользуется
    private static Sprite cachedCircleSprite;

    // ─────────────────────────────────────────────────────────────
    // UNITY LIFECYCLE
    // ─────────────────────────────────────────────────────────────

    private void Awake()
    {
        // Получаем или создаём CanvasGroup, нужна для fade всего графика сразу
        canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
    }

    // ─────────────────────────────────────────────────────────────
    // ПУБЛИЧНЫЙ API
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Главный метод: принимает данные измерений и полностью перерисовывает график.
    /// </summary>
    public void Draw(List<MeasurementDTO> data)
    {
        Clear();

        if (data == null || data.Count == 0)
            return;

        // Принудительно обновляем Canvas, чтобы получить актуальный rect контейнера
        Canvas.ForceUpdateCanvases();

        // ── Вычисляем границы рабочей области с учётом отступов ──
        float W  = graphContainer.rect.width;
        float H  = graphContainer.rect.height;
        float x0 = -W * 0.5f + padLeft;
        float x1 =  W * 0.5f - padRight;
        float y0 = -H * 0.5f + padBottom;
        float y1 =  H * 0.5f - padTop;

        // ── Находим максимумы по осям для нормализации координат ──
        float maxH = 0f, maxT = 0f;
        foreach (var d in data)
        {
            if (d.height_meters > maxH) maxH = d.height_meters;
            if (d.time_seconds  > maxT) maxT = d.time_seconds;
        }
        // Защита от деления на ноль при пустых данных
        if (maxH <= 0f) maxH = 1f;
        if (maxT <= 0f) maxT = 1f;

        // ── Переводим данные в экранные координаты ──
        // Ось X = время, ось Y = высота (перевёрнута: 0м вверху → ny = 1 - h/3)
        Vector2[] positions = new Vector2[data.Count];
        for (int i = 0; i < data.Count; i++)
        {
            float nx = data[i].time_seconds  / maxT;
            float ny = 1f - data[i].height_meters / 3f;   // Фиксированная шкала 0..3 м
            positions[i] = new Vector2(
                Mathf.Lerp(x0, x1, nx),
                Mathf.Lerp(y0, y1, ny)
            );
        }

        // ── Рисуем фоновую сетку и оси (без анимации) ──
        DrawGridAndAxes(x0, x1, y0, y1, maxH, maxT);

        // ── Строим сглаженную кривую Catmull-Rom поверх ключевых точек ──
        List<Vector2> spline = GenerateSmoothSpline(positions, SplineSubdivisions);

        // Заливка под кривой: градиент сверху-вниз
        GraphGlowFill.Create(graphContainer, spline, y0);

        // ── Формируем анимационную последовательность ──
        Sequence seq = DOTween.Sequence();

        // Шаг 1: появление всего холста
        seq.Append(canvasGroup.DOFade(1f, fadeDuration).SetEase(Ease.OutCubic));

        // Шаг 2: последовательное появление сегментов линии вдоль кривой
        AnimateSplineSegments(seq, spline, positions.Length);

        // Шаг 3: появление точек данных с задержкой (stagger)
        AnimateDataPoints(seq, positions, data);
    }

    // ─────────────────────────────────────────────────────────────
    // АНИМАЦИЯ — СЕГМЕНТЫ КРИВОЙ
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Добавляет в Sequence анимацию сегментов сглаженной кривой.
    /// Каждый сегмент «вырастает» из начальной точки вправо.
    /// </summary>
    private void AnimateSplineSegments(Sequence seq, List<Vector2> spline, int dataPointCount)
    {
        if (spline.Count < 2) return;

        float totalSegments = spline.Count - 1;

        for (int i = 1; i < spline.Count; i++)
        {
            Vector2 from = spline[i - 1];
            Vector2 to   = spline[i];

            // Задержка пропорциональна позиции сегмента вдоль всей кривой
            float progress = (i - 1) / totalSegments;
            float delay    = fadeDuration + progress * (dataPointCount - 1) * pointStagger;

            // Внутреннее резкое свечение (тонкий ореол вокруг линии)
            UILineGlow.Create(graphContainer, from, to, lineThickness, lineColor, InnerGlowSize);

            // Внешнее мягкое свечение (широкий полупрозрачный ореол)
            UILineGlow.Create(graphContainer, from, to, lineThickness, lineColor, OuterGlowSize);

            // Основная линия — анимируется расширением по ширине от 0 до полной длины
            RectTransform line      = MakeLine(from, to, lineThickness, lineColor);
            float          fullWidth = line.sizeDelta.x;
            line.sizeDelta = new Vector2(0f, lineThickness);    // Начальное состояние: нулевая ширина

            seq.Insert(delay,
                line.DOSizeDelta(new Vector2(fullWidth, lineThickness), lineDuration / 3f)
                    .SetEase(Ease.OutCubic)
            );
        }
    }

    // ─────────────────────────────────────────────────────────────
    // АНИМАЦИЯ — ТОЧКИ ДАННЫХ
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Добавляет в Sequence анимацию кружков точек и подписей над ними.
    /// Кружки появляются с OutBack-bounce, со stagger-задержкой.
    /// </summary>
    private void AnimateDataPoints(Sequence seq, Vector2[] positions, List<MeasurementDTO> data)
    {
        for (int i = 0; i < positions.Length; i++)
        {
            float delay = fadeDuration + i * pointStagger;
            Vector2 pos = positions[i];

            // Внешний белый обод точки (рисуется первым, находится «под» заливкой)
            RectTransform rim = MakeCircle(pos, pointRadius + rimThickness, pointRimColor, "PointRim");
            rim.localScale = Vector3.zero;

            // Цветная заливка точки
            RectTransform fill = MakeCircle(pos, pointRadius, pointFillColor, "PointFill");
            fill.localScale = Vector3.zero;

            // Текстовая подпись со значением времени, расположена над точкой
            MakeLabel(
                $"{data[i].time_seconds:F2}с",
                pos + new Vector2(0f, 40f),
                labelColor,
                labelFontSize - 2,
                TextAlignmentOptions.Center
            );

            // Анимация: обод появляется чуть раньше заливки для эффекта «раскрытия»
            seq.Insert(delay,        rim.DOScale(1f, pointDuration).SetEase(Ease.OutBack));
            seq.Insert(delay + 0.05f, fill.DOScale(1f, pointDuration).SetEase(Ease.OutBack));
        }
    }

    // ─────────────────────────────────────────────────────────────
    // CATMULL-ROM СПЛАЙН
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Строит сглаженную кривую через ключевые точки knots методом Catmull-Rom.
    /// Каждый отрезок между соседними knots разбивается на subdivisions шагов.
    /// Концевые фантомные точки зеркалируют первую/последнюю для корректного касания.
    /// </summary>
    private static List<Vector2> GenerateSmoothSpline(Vector2[] knots, int subdivisions)
    {
        var spline = new List<Vector2>(knots.Length * subdivisions);
        if (knots.Length < 2) return spline;

        for (int i = 0; i < knots.Length - 1; i++)
        {
            // Catmull-Rom требует 4 контрольные точки; для крайних сегментов дублируем соседнюю
            Vector2 p0 = (i == 0)                  ? knots[i]     : knots[i - 1];
            Vector2 p1 =                              knots[i];
            Vector2 p2 =                              knots[i + 1];
            Vector2 p3 = (i == knots.Length - 2)   ? knots[i + 1] : knots[i + 2];

            for (int step = (i > 0 ? 1 : 0); step <= subdivisions; step++)
            {
                // step начинается с 1 для промежуточных сегментов — пропускаем дубликат стыка
                float t     = step / (float)subdivisions;
                float t2    = t * t;
                float t3    = t2 * t;

                // Стандартная формула Catmull-Rom с коэффициентом 0.5
                Vector2 point = 0.5f * (
                    2f * p1 +
                    (-p0 + p2)                  * t  +
                    (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                    (-p0 + 3f * p1 - 3f * p2 + p3)     * t3
                );

                spline.Add(point);
            }
        }

        return spline;
    }

    // ─────────────────────────────────────────────────────────────
    // СЕТКА И ОСИ
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Рисует горизонтальные и вертикальные линии сетки, оси X/Y, подписи значений и названия осей.
    /// Все элементы статичные (без анимации).
    /// </summary>
    private void DrawGridAndAxes(float x0, float x1, float y0, float y1, float maxH, float maxT)
    {
        float smallFont = labelFontSize + 8f;   // Размер цифр на делениях осей
        float bigFont   = labelFontSize + 12f;  // Размер названий осей («Высота», «Время»)

        // ── Горизонтальные линии сетки + подписи значений высоты (Y) ──
        for (int i = 0; i <= HeightScaleMax; i++)
        {
            float t = i / (float)HeightScaleMax;
            float y = Mathf.Lerp(y0, y1, t);

            MakeLine(new Vector2(x0, y), new Vector2(x1, y), GridWidth, gridColor);

            // Подпись: значения сверху вниз (3, 2, 1, 0)
            MakeLabel(
                $"{HeightScaleMax - i}",
                new Vector2(x0 - 100f, y),
                labelColor, smallFont,
                TextAlignmentOptions.Right
            );
        }

        // ── Вертикальные линии сетки + подписи значений времени (X) ──
        for (int i = 0; i <= TimeSteps; i++)
        {
            float t     = i / (float)TimeSteps;
            float x     = Mathf.Lerp(x0, x1, t);
            float value = maxT * t;

            MakeLine(new Vector2(x, y0), new Vector2(x, y1), GridWidth, gridColor);

            // Нулевую отметку не подписываем — она совпадает с осью Y
            if (i != 0)
            {
                MakeLabel(
                    $"{value:F2}",
                    new Vector2(x, y1 + 70f),
                    labelColor, smallFont,
                    TextAlignmentOptions.Center
                );
            }
        }

        // ── Оси координат (более толстые и непрозрачные) ──
        MakeLine(new Vector2(x0, y1), new Vector2(x1, y1), AxisWidth, axisColor); // Ось X (сверху)
        MakeLine(new Vector2(x0, y0), new Vector2(x0, y1), AxisWidth, axisColor); // Ось Y (слева)

        // ── Названия осей ──
        MakeLabel("Высота",    new Vector2(x0 - 60f,          (y0 + y1) * 0.5f), labelColor, bigFont, TextAlignmentOptions.Center, 90f);
        MakeLabel("Время (с)", new Vector2((x0 + x1) * 0.5f,  y0 - 500f),        labelColor, bigFont, TextAlignmentOptions.Center);
    }

    // ─────────────────────────────────────────────────────────────
    // UI-ПРИМИТИВЫ (фабричные методы)
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Создаёт прямоугольный UI-элемент, повёрнутый между двумя точками — визуальная «линия».
    /// Опорная точка (pivot) сдвинута в левый край, поэтому anchoredPosition = start.
    /// </summary>
    private RectTransform MakeLine(Vector2 start, Vector2 end, float thickness, Color color)
    {
        GameObject go = new GameObject("Line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(graphContainer, false);

        go.GetComponent<Image>().color = color;

        RectTransform rt = go.GetComponent<RectTransform>();
        SetCenterAnchor(rt);

        float dist = Vector2.Distance(start, end);
        Vector2 dir = (end - start).normalized;

        rt.sizeDelta        = new Vector2(dist, thickness);
        rt.anchoredPosition = start;
        rt.pivot            = new Vector2(0f, 0.5f);   // Левый край — от него «растёт» линия
        rt.localRotation    = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

        elements.Add(go);
        return rt;
    }

    /// <summary>
    /// Создаёт круглый UI-элемент заданного радиуса и цвета.
    /// Использует кэшированный текстурный спрайт круга (создаётся один раз).
    /// </summary>
    private RectTransform MakeCircle(Vector2 anchoredPos, float radius, Color color, string goName)
    {
        GameObject go = new GameObject(goName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(graphContainer, false);

        Image img = go.GetComponent<Image>();
        img.sprite = GetCircleSprite();     // Кэшированный спрайт — нет аллокации Texture2D каждый раз
        img.color  = color;
        // Примечание: new Material() здесь НЕ создаётся — используется дефолтный материал Image

        RectTransform rt = go.GetComponent<RectTransform>();
        SetCenterAnchor(rt);

        rt.sizeDelta        = new Vector2(radius * 2f, radius * 2f);
        rt.anchoredPosition = anchoredPos;

        elements.Add(go);
        return rt;
    }

    /// <summary>
    /// Создаёт TextMeshProUGUI-подпись с заданными параметрами позиции и форматирования.
    /// Опциональный параметр rotation позволяет вращать подпись (используется для оси Y).
    /// </summary>
    private void MakeLabel(
        string text,
        Vector2 anchoredPos,
        Color color,
        float fontSize,
        TextAlignmentOptions align,
        float rotation = 0f)
    {
        GameObject go = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(graphContainer, false);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text               = text;
        tmp.fontSize           = fontSize;
        tmp.color              = color;
        tmp.alignment          = align;
        tmp.enableWordWrapping = false;
        if (labelFont != null) tmp.font = labelFont;

        RectTransform rt = go.GetComponent<RectTransform>();
        SetCenterAnchor(rt);
        rt.sizeDelta        = new Vector2(180f, 50f);
        rt.anchoredPosition = anchoredPos;
        rt.localRotation    = Quaternion.Euler(0f, 0f, rotation);

        elements.Add(go);
    }

    // ─────────────────────────────────────────────────────────────
    // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Выставляет anchor и pivot RectTransform в центр (0.5, 0.5).
    /// Используется во всех MakeXxx-методах для единообразного позиционирования.
    /// </summary>
    private static void SetCenterAnchor(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
    }

    /// <summary>
    /// Возвращает кэшированный спрайт белого круга 64×64 пикселя.
    /// Создаётся единожды через SetPixels (быстрее, чем поточечный SetPixel).
    /// </summary>
    private static Sprite GetCircleSprite()
    {
        if (cachedCircleSprite != null) return cachedCircleSprite;

        const int size   = 64;
        const float half = size / 2f;

        Texture2D tex    = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[]   pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx   = x + 0.5f - half;
            float dy   = y + 0.5f - half;
            // Сравниваем квадраты дистанций — избегаем Sqrt
            pixels[y * size + x] = (dx * dx + dy * dy < half * half) ? Color.white : Color.clear;
        }

        tex.SetPixels(pixels);
        tex.Apply();

        cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return cachedCircleSprite;
    }

    // ─────────────────────────────────────────────────────────────
    // ОЧИСТКА
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Останавливает все DOTween-анимации на этом объекте,
    /// уничтожает все созданные UI-элементы и сбрасывает alpha в 0.
    /// Вызывается перед каждой перерисовкой и при уничтожении объекта.
    /// </summary>
    private void Clear()
    {
        DOTween.Kill(canvasGroup);
        canvasGroup.alpha = 0f;

        // Уничтожаем объекты из нашего списка
        foreach (GameObject e in elements)
            if (e != null) Destroy(e);
        elements.Clear();

        // Страховочная очистка контейнера (на случай объектов, созданных вне elements)
        for (int i = graphContainer.childCount - 1; i >= 0; i--)
            Destroy(graphContainer.GetChild(i).gameObject);
    }
}