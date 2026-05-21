using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Кастомный UI-меш: градиентная заливка под кривой графика.
/// Наследуется от MaskableGraphic — Unity сам вызывает OnPopulateMesh при перестройке.
/// Цвет: яркий (полупрозрачный) у линии → полностью прозрачный у нижней границы.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class GraphGlowFill : MaskableGraphic
{
    // ─────────────────────────────────────────────────────────────
    // ЦВЕТ СВЕЧЕНИЯ (константа, чтобы не аллоцировать Color в цикле)
    // ─────────────────────────────────────────────────────────────

    // Цвет верхней кромки заливки (у самой линии графика)
    private static readonly Color TopColor    = new Color(0.2f, 0.85f, 1f, 0.22f);

    // Цвет нижней кромки заливки (у нулевой линии — полностью прозрачный)
    private static readonly Color BottomColor = new Color(0.2f, 0.85f, 1f, 0f);

    // ─────────────────────────────────────────────────────────────
    // ДАННЫЕ
    // ─────────────────────────────────────────────────────────────

    // Точки сглаженной кривой в локальных координатах контейнера
    private List<Vector2> points;

    // Y-координата нижней границы заливки (обычно y0 рабочей области)
    private float bottomY;

    // ─────────────────────────────────────────────────────────────
    // ПУБЛИЧНЫЙ API
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Передаёт новые точки кривой и запускает перестройку меша.
    /// Вызывается один раз при создании объекта через Create().
    /// </summary>
    public void SetPoints(List<Vector2> p, float bottom)
    {
        points  = p;
        bottomY = bottom;
        SetVerticesDirty(); // Сигнал Unity: перерисовать меш в следующем кадре
    }

    // ─────────────────────────────────────────────────────────────
    // ПОСТРОЕНИЕ МЕША
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Вызывается Unity-канвасом при перестройке геометрии.
    /// Строит трапециевидные квады для каждого отрезка кривой:
    ///   v1 (TopLeft) ── v2 (TopRight)
    ///     ↓                ↓
    ///   v4 (BottomLeft) ── v3 (BottomRight)
    /// Два треугольника на квад: (0,1,2) и (0,2,3).
    /// </summary>
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        if (points == null || points.Count < 2) return;

        // Переиспользуем один UIVertex вместо создания нового на каждую вершину
        UIVertex vert = UIVertex.simpleVert;

        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector2 topLeft     = points[i];
            Vector2 topRight    = points[i + 1];
            Vector2 bottomLeft  = new Vector2(topLeft.x,  bottomY);
            Vector2 bottomRight = new Vector2(topRight.x, bottomY);

            int baseIndex = vh.currentVertCount;    // Индекс первой вершины текущего квада

            // Верхние вершины — яркие (полупрозрачные)
            vert.color    = TopColor;
            vert.position = topLeft;   vh.AddVert(vert);   // index + 0
            vert.position = topRight;  vh.AddVert(vert);   // index + 1

            // Нижние вершины — полностью прозрачные (эффект fade-out вниз)
            vert.color    = BottomColor;
            vert.position = bottomRight; vh.AddVert(vert); // index + 2
            vert.position = bottomLeft;  vh.AddVert(vert); // index + 3

            // Квад = два CCW-треугольника
            vh.AddTriangle(baseIndex, baseIndex + 1, baseIndex + 2);
            vh.AddTriangle(baseIndex, baseIndex + 2, baseIndex + 3);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // ФАБРИЧНЫЙ МЕТОД
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Создаёт и настраивает GraphGlowFill как дочерний объект parent.
    /// RectTransform намеренно оставляется нулевым — меш задаётся абсолютными координатами
    /// из SetPoints, поэтому размер rect не влияет на отрисовку.
    /// </summary>
    public static GraphGlowFill Create(Transform parent, List<Vector2> points, float bottomY)
    {
        GameObject go = new GameObject(
            "GraphGlowFill",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(GraphGlowFill)
        );
        go.transform.SetParent(parent, false);

        // Центрированный anchor с нулевым размером — меш позиционируется сам через вершины
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.zero;

        GraphGlowFill fill = go.GetComponent<GraphGlowFill>();
        fill.raycastTarget = false; // Заливка декоративная — не мешает кликам
        fill.SetPoints(points, bottomY);

        return fill;
    }
}