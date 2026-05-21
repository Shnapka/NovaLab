using UnityEngine;
using UnityEngine.UI;


/// Статический фабричный класс: создаёт UI-объект «свечение вокруг линии».
/// Каждый вызов Create() порождает один RectTransform с Image и градиентным спрайтом.
/// Используется дважды на каждый сегмент кривой: внутреннее (узкое) и внешнее (широкое) свечение.

public static class UILineGlow
{
    // ─────────────────────────────────────────────────────────────
    // КЭШИРОВАННЫЙ СПРАЙТ
    // ─────────────────────────────────────────────────────────────

    // Спрайт создаётся один раз и разделяется между всеми экземплярами свечения.
    // Texture2D содержит вертикальный градиент: белый по центру → прозрачный к краям.
    private static Sprite glowSprite;

    // ─────────────────────────────────────────────────────────────
    // ФАБРИЧНЫЙ МЕТОД
    // ─────────────────────────────────────────────────────────────


    /// Создаёт дочерний UI-объект «Glow», расположенный вдоль отрезка start→end.

    ///    Родительский Transform (обычно graphContainer)        
    ///   Начальная точка отрезка в координатах контейнера      
    ///   Конечная точка отрезка                              
    /// Толщина базовой линии (к ней добавляется glowSize)     
    ///  Цвет свечения (alpha перезаписывается на 0.12f)     
    /// Дополнительная ширина ореола по вертикали               
    public static RectTransform Create(
        Transform parent,
        Vector2 start,
        Vector2 end,
        float thickness,
        Color color,
        float glowSize)
    {
        GameObject go = new GameObject(
            "Glow",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        go.transform.SetParent(parent, false);

        // Настройка Image: Sliced позволяет растягивать спрайт без деформации краёв
        Image img = go.GetComponent<Image>();
        img.sprite = glowSprite != null ? glowSprite : (glowSprite = CreateGlowSprite());
        img.type   = Image.Type.Sliced;

        // Цвет свечения: берём оттенок линии, но делаем полупрозрачным
        Color glowColor = color;
        glowColor.a = 0.12f;
        img.color   = glowColor;

        // ── Позиционирование и поворот ──
        RectTransform rt  = go.GetComponent<RectTransform>();
        Vector2       dir = (end - start).normalized;
        float         len = Vector2.Distance(start, end);

        // Pivot в левом краю — anchoredPosition = start, объект «вырастает» вправо
        rt.anchorMin        = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot            = new Vector2(0f, 0.5f);
        rt.sizeDelta        = new Vector2(len, thickness + glowSize);
        rt.anchoredPosition = start;
        rt.rotation         = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

        return rt;
    }

    // ─────────────────────────────────────────────────────────────
    // ГЕНЕРАЦИЯ СПРАЙТА СВЕЧЕНИЯ
    // ─────────────────────────────────────────────────────────────


    /// Процедурно генерирует текстуру 32×256 с вертикальным градиентом:
    ///   центр (y=0.5) → alpha = 1.0  (яркая середина)
    ///   края  (y=0,1) → alpha = 0.0  (прозрачные границы)
    /// Функция затухания: pow(1 - |normalized|, 3.5) — плавный «мягкий» falloff.
 
    private static Sprite CreateGlowSprite()
    {
        const int width  = 32;
        const int height = 256;

        Texture2D tex    = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[]   pixels = new Color[width * height];   // Массив заполняется построчно через SetPixels

        for (int y = 0; y < height; y++)
        {
            // normalized: 0 = центр строки, 1 = край
            float normalized = Mathf.Abs((y / (float)(height - 1)) * 2f - 1f);
            float alpha      = Mathf.Pow(1f - normalized, 3.5f); // Кубический+ falloff для мягких краёв
            Color rowColor   = new Color(1f, 1f, 1f, alpha);

            int rowStart = y * width;
            for (int x = 0; x < width; x++)
                pixels[rowStart + x] = rowColor;   // Все пиксели в строке одинакового цвета
        }

        tex.SetPixels(pixels);  // SetPixels (массив) быстрее, чем SetPixel в цикле
        tex.Apply();

        // Border = 0 — нет Nine-Slice границ, весь спрайт растягивается свободно
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
    }
}