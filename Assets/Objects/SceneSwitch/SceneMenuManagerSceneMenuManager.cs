using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro; // Удалите эту строку, если используете устаревший Text, а не TextMeshPro

/// <summary>
/// Динамически создаёт кнопки в Panel для каждой сцены из списка.
/// 
/// Настройка в инспекторе:
///   1. Button Prefab  — префаб кнопки (должен содержать компонент Button
///                       и TextMeshProUGUI / Text на дочернем объекте).
///   2. Button Container — Transform панели, куда добавляются кнопки
///                         (рекомендуется Vertical/Horizontal Layout Group).
///   3. Scenes          — список записей: имя сцены + отображаемый текст.
/// </summary>
public class SceneMenuManager : MonoBehaviour
{
    // ---------------------------------------------------------------
    // Вложенный класс для одной записи в списке сцен
    // ---------------------------------------------------------------
    [System.Serializable]
    public class SceneEntry
    {
        [Tooltip("Точное имя сцены (как в Build Settings)")]
        public string sceneName;

        [Tooltip("Текст на кнопке. Если пусто — используется sceneName")]
        public string buttonLabel;
    }

    // ---------------------------------------------------------------
    // Инспекторные поля
    // ---------------------------------------------------------------
    [Header("Ссылки")]
    [SerializeField] private GameObject buttonPrefab;
    [SerializeField] private Transform  buttonContainer;

    [Header("Список сцен")]
    [SerializeField] private List<SceneEntry> scenes = new();

    [Header("Опции")]
    [Tooltip("Скрывать кнопку текущей сцены?")]
    [SerializeField] private bool hideCurrentScene = true;

    // ---------------------------------------------------------------
    // Список порождённых кнопок (чтобы при необходимости убрать/обновить)
    // ---------------------------------------------------------------
    private readonly List<GameObject> _spawnedButtons = new();

    // ---------------------------------------------------------------
    // Unity
    // ---------------------------------------------------------------
    private void Start()
    {
        BuildButtons();
    }

    // ---------------------------------------------------------------
    // Публичный API
    // ---------------------------------------------------------------

    /// <summary>
    /// Пересоздаёт все кнопки (вызывайте после изменения списка сцен в рантайме).
    /// </summary>
    public void RebuildButtons()
    {
        ClearButtons();
        BuildButtons();
    }

    // ---------------------------------------------------------------
    // Внутренняя логика
    // ---------------------------------------------------------------
    private void BuildButtons()
    {
        if (!ValidateReferences()) return;

        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

        foreach (SceneEntry entry in scenes)
        {
            if (string.IsNullOrWhiteSpace(entry.sceneName))
            {
                Debug.LogWarning("[SceneMenuManager] Запись с пустым именем сцены пропущена.");
                continue;
            }

            // Скрываем кнопку текущей сцены, если включена опция
            if (hideCurrentScene && entry.sceneName == currentScene)
                continue;

            GameObject buttonGO = Instantiate(buttonPrefab, buttonContainer);
            buttonGO.name = $"Btn_{entry.sceneName}";

            // Устанавливаем текст
            string label = string.IsNullOrEmpty(entry.buttonLabel) ? entry.sceneName : entry.buttonLabel;
            SetButtonLabel(buttonGO, label);

            // Вешаем обработчик через замыкание
            Button btn = buttonGO.GetComponent<Button>();
            if (btn != null)
            {
                // Копируем имя сцены в локальную переменную — иначе замыкание захватит изменяемую ссылку
                string sceneToLoad = entry.sceneName;
                btn.onClick.AddListener(() => OnSceneButtonClicked(sceneToLoad));
            }
            else
            {
                Debug.LogWarning($"[SceneMenuManager] Префаб кнопки не содержит компонент Button ({buttonGO.name}).");
            }

            _spawnedButtons.Add(buttonGO);
        }
    }

    private void ClearButtons()
    {
        foreach (GameObject btn in _spawnedButtons)
        {
            if (btn != null) Destroy(btn);
        }
        _spawnedButtons.Clear();
    }

    private void OnSceneButtonClicked(string sceneName)
    {
        if (CameraTransition.Instance != null)
        {
            CameraTransition.Instance.SwitchSceneWithSpin(sceneName);
        }
        else
        {
            // Fallback: моментальная загрузка без анимации
            Debug.LogWarning("[SceneMenuManager] CameraTransition.Instance не найден — загружаем сцену напрямую.");
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
        }
    }

    /// <summary>
    /// Ищет компонент метки (TextMeshProUGUI или Text) в кнопке и её детях и задаёт текст.
    /// </summary>
    private static void SetButtonLabel(GameObject buttonGO, string label)
    {
        // Сначала пробуем TextMeshPro
        TMP_Text tmp = buttonGO.GetComponentInChildren<TMP_Text>(includeInactive: true);
        if (tmp != null)
        {
            tmp.text = label;
            return;
        }

        // Fallback — устаревший UI Text
        Text legacyText = buttonGO.GetComponentInChildren<Text>(includeInactive: true);
        if (legacyText != null)
        {
            legacyText.text = label;
            return;
        }

        Debug.LogWarning($"[SceneMenuManager] Не найден компонент TMP_Text или Text в префабе кнопки ({buttonGO.name}).");
    }

    private bool ValidateReferences()
    {
        if (buttonPrefab == null)
        {
            Debug.LogError("[SceneMenuManager] Button Prefab не назначен!");
            return false;
        }

        if (buttonContainer == null)
        {
            Debug.LogError("[SceneMenuManager] Button Container не назначен!");
            return false;
        }

        if (scenes == null || scenes.Count == 0)
        {
            Debug.LogWarning("[SceneMenuManager] Список сцен пуст.");
            return false;
        }

        return true;
    }

    // ---------------------------------------------------------------
    // Отображение в редакторе (опционально)
    // ---------------------------------------------------------------
#if UNITY_EDITOR
    private void OnValidate()
    {
        // Авто-заполняем buttonLabel из sceneName, если он пустой
        if (scenes == null) return;
        foreach (SceneEntry entry in scenes)
        {
            if (string.IsNullOrEmpty(entry.buttonLabel) && !string.IsNullOrEmpty(entry.sceneName))
                entry.buttonLabel = entry.sceneName;
        }
    }
#endif
}