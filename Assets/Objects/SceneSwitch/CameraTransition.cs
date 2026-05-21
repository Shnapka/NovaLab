using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CameraTransition : MonoBehaviour
{
    public static CameraTransition Instance { get; private set; }

    [Header("Настройки перехода")]
    [SerializeField] private float transitionDuration = 0.5f;
    [SerializeField] private Vector3 rotationAxis = new Vector3(0, 180, 0);

    private bool _isTransitioning;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }


    /// Переключает сцену с анимацией вращения камеры.
    /// Повторные вызовы во время перехода игнорируются.

    public void SwitchSceneWithSpin(string sceneName)
    {
        if (_isTransitioning) return;
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("[CameraTransition] Имя сцены пустое.");
            return;
        }

        StartCoroutine(SpinAndLoad(sceneName));
    }

    private IEnumerator SpinAndLoad(string sceneName)
    {
        _isTransitioning = true;

        // --- 1. Выход из текущей сцены ---
        yield return StartCoroutine(RotateCamera(rotationAxis, EaseMode.EaseIn));

        // --- 2. Загрузка новой сцены ---
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        asyncLoad.allowSceneActivation = true;

        while (!asyncLoad.isDone)
            yield return null;

        // --- 3. Вход в новую сцену ---
        yield return StartCoroutine(RotateCamera(rotationAxis, EaseMode.EaseOut));

        _isTransitioning = false;
    }

    private enum EaseMode { EaseIn, EaseOut }


    /// Поворачивает главную камеру на заданный угол.
    /// EaseIn  — разгон  (плавное начало).
    /// EaseOut — торможение (плавный конец).

    private IEnumerator RotateCamera(Vector3 axis, EaseMode easeMode)
    {
        Transform cam = Camera.main != null ? Camera.main.transform : transform;
        Quaternion startRot = cam.rotation;
        Quaternion endRot   = startRot * Quaternion.Euler(axis);

        for (float elapsed = 0f; elapsed < transitionDuration; elapsed += Time.deltaTime)
        {
            // Переназначаем cam на случай смены сцены между кадрами
            if (cam == null) cam = Camera.main != null ? Camera.main.transform : transform;

            float t = Mathf.Clamp01(elapsed / transitionDuration);
            float smooth = easeMode == EaseMode.EaseIn
                ? t * t               // квадратичный разгон
                : 1f - (1f - t) * (1f - t); // квадратичное торможение

            cam.rotation = Quaternion.Lerp(startRot, endRot, smooth);
            yield return null;
        }

        if (cam != null) cam.rotation = endRot;
    }
}