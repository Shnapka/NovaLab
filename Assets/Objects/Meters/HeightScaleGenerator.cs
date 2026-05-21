using UnityEngine;
using TMPro;

public class HeightScaleGenerator : MonoBehaviour
{
    [Header("Настройки шкалы")]
    public GameObject meterPrefab;
    public int maxMeters = 3;
    public float unitPerMeter = 1.0f;

    // Флаг, чтобы скрипт понимал: он главный или это созданный клон
    [HideInInspector] public bool isClone = false;

    void Start()
    {
        // Если это клон, просто выходим и ничего не генерируем
        if (isClone) return;

        GenerateScale();
    }

    void GenerateScale()
    {
        if (meterPrefab == null)
        {
            Debug.LogWarning("Забыли назначить Meter Prefab в инспекторе!");
            return;
        }

        for (int i = 1; i <= maxMeters; i++)
        {
            // Создаем копию
            GameObject newMeter = Instantiate(meterPrefab, transform);
            
            // Настраиваем клон, чтобы он не начал плодить сам себя
            HeightScaleGenerator cloneScript = newMeter.GetComponent<HeightScaleGenerator>();
            if (cloneScript != null)
            {
                cloneScript.isClone = true; 
            }

            // Позиция: i * 1 метр вверх
            newMeter.transform.localPosition = new Vector3(0, i * unitPerMeter, 0);
            newMeter.transform.localRotation = Quaternion.identity;

            // Меняем текст
            TextMeshProUGUI textComp = newMeter.GetComponentInChildren<TextMeshProUGUI>();
            if (textComp != null)
            {
                textComp.text = i.ToString();
            }
        }
    }
    public float[] GetTargetHeights()
{
    float[] heights = new float[maxMeters];
    for (int i = 0; i < maxMeters; i++)
    {
        heights[i] = (i + 1) * unitPerMeter; // Выдаст [1.0, 2.0, 3.0]
    }
    return heights;
}
}