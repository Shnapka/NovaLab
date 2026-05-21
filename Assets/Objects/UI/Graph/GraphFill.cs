using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


/// Статический фабричный класс: создаёт простую прямоугольную заливку под графиком.
/// Это «дешёвая» альтернатива GraphGlowFill — один Image без кастомного меша.
/// Применяется, когда градиент не нужен (например, для статичного фона полосы).
///
/// ВНИМАНИЕ: заливка аппроксимирует область ПРЯМОУГОЛЬНИКОМ от первой до последней точки.
/// Для точного следования кривой используйте GraphGlowFill.

public static class GraphFill
{

    /// Создаёт дочерний GameObject с Image, закрашивающий область под графиком.
    /// Размер и позиция вычисляются по крайним точкам списка points.

    /// Родительский Transform          
    /// Точки кривой; используются только первая и последняя (X и Y)    
    /// Y-координата нижней границы (нулевая линия графика)              
    /// Цвет заливки; alpha принудительно устанавливается в 0.14f      
    public static void CreateFill(Transform parent, List<Vector2> points, float bottomY, Color color)
    {
        if (points == null || points.Count < 2) return; // Нечего рисовать без точек

        GameObject go = new GameObject("Fill", typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);

        // Полупрозрачная заливка: сохраняем оттенок цвета, но фиксируем alpha
        Color fillColor = color;
        fillColor.a = 0.14f;
        go.GetComponent<Image>().color = fillColor;

        // ── Вычисляем прямоугольник заливки ──
        float minX    = points[0].x;
        float maxX    = points[points.Count - 1].x;
        float topY    = points[points.Count - 1].y;     // Y последней точки кривой (правый край)
        float centerX = (minX + maxX) * 0.5f;
        float centerY = (topY + bottomY) * 0.5f;

        RectTransform rt = go.GetComponent<RectTransform>();

        // Центрированный anchor + pivot = стандартный способ позиционирования в GraphUI
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta        = new Vector2(maxX - minX, Mathf.Abs(topY - bottomY));
        rt.anchoredPosition = new Vector2(centerX, centerY);
    }
}