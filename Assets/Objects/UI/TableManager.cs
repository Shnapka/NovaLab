using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TableManager : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private GameObject rowPrefab;
    [SerializeField] private Transform tableRoot;

    [Header("Цвета фона (Image на Row префабе)")]
    [SerializeField] private Color rowColorEven = new Color(0.13f, 0.22f, 0.46f, 1f);
    [SerializeField] private Color rowColorOdd = new Color(0.18f, 0.30f, 0.58f, 1f);

    [Header("Цвета текста")]
    [SerializeField] private Color heightColor = new Color(0.42f, 0.94f, 0.62f, 1f);
    [SerializeField] private Color timeColor = new Color(0.52f, 0.84f, 1.00f, 1f);

    [Header("Анимация")]
    [SerializeField] private float animDuration = 0.35f;  // секунды
    [SerializeField] private float slideOffset = 20f;    // строка вплывает снизу на N пикселей

    private int _rowCount = 0;

    // ── Подписка ──────────────────────────────────────────────────────────────

    private void OnEnable() => GameEvents.OnExperimentAdded += HandleExperiment;
    private void OnDisable() => GameEvents.OnExperimentAdded -= HandleExperiment;

    private void HandleExperiment(MeasurementDTO m) => AddRow(m.height_meters, m.time_seconds);

    // ── Добавление строки ─────────────────────────────────────────────────────

    private void AddRow(float height, float time)
    {
        if (rowPrefab == null || tableRoot == null) return;

        _rowCount++;

        GameObject newRow = Instantiate(rowPrefab, tableRoot);
        newRow.SetActive(true);

        // Фон через Image на самом префабе
        Image bg = newRow.GetComponent<Image>();
        if (bg != null)
            bg.color = (_rowCount % 2 == 0) ? rowColorEven : rowColorOdd;

        // Текст
        TextMeshProUGUI[] cells = newRow.GetComponentsInChildren<TextMeshProUGUI>();
        if (cells.Length >= 2)
        {
            cells[0].text = height.ToString("F1") + " м";
            cells[0].color = heightColor;
            cells[0].enableWordWrapping = false;
            cells[0].overflowMode = TextOverflowModes.Overflow;

            cells[1].text = time.ToString("F3") + " с";
            cells[1].color = timeColor;
            cells[1].enableWordWrapping = false;
            cells[1].overflowMode = TextOverflowModes.Overflow;
        }

        // Запускаем анимацию
        StartCoroutine(AnimateIn(newRow));
    }

    // ── Анимация: fade + slide снизу ──────────────────────────────────────────

    private IEnumerator AnimateIn(GameObject row)
    {
        CanvasGroup cg = row.GetComponent<CanvasGroup>();
        if (cg == null) cg = row.AddComponent<CanvasGroup>();

        cg.alpha = 0f;

        // Ждём один кадр — Layout Group пересчитает позиции
        yield return null;

        RectTransform rt = row.GetComponent<RectTransform>();
        Vector2 endPos = rt.anchoredPosition;
        Vector2 startPos = endPos + Vector2.down * slideOffset;
        rt.anchoredPosition = startPos;

        float elapsed = 0f;
        while (elapsed < animDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / animDuration);
            float eased = EaseOutCubic(t);

            cg.alpha = eased;
            rt.anchoredPosition = Vector2.Lerp(startPos, endPos, eased);

            yield return null;
        }

        cg.alpha = 1f;
        rt.anchoredPosition = endPos;
    }

    // ── Ease-out кубическая ───────────────────────────────────────────────────

    private static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

    // ── Очистка ───────────────────────────────────────────────────────────────

    public void ClearTable()
    {
        StopAllCoroutines();
        _rowCount = 0;

        foreach (Transform child in tableRoot)
        {
            if (child.name == "Header") continue;
            Destroy(child.gameObject);
        }
    }
}