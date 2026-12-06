using System;
using System.Collections.Generic;
using FleetDuel.Core;
using FleetDuel.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FleetDuel.Presentation.Board
{
    /// <summary>
    /// A square grid with optional A–J / 1–10 labels. Cells are plain Images (no per-cell components); taps are
    /// mapped to cells from the pointer position. Layers: cells → ships → markers → highlights.
    /// </summary>
    public sealed class BoardView : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Image[,] _cells;
        private Image[,] _markers;
        private Image[,] _highlights;
        private MarkerKind[,] _markerKinds;
        private Image _pressed;
        private Coord? _pressedCell;

        public event Action<Coord> CellTapped;

        public RectTransform Rect { get; private set; }

        /// <summary>The cell area; local origin is its top-left corner.</summary>
        public RectTransform Grid { get; private set; }

        public RectTransform ShipLayer { get; private set; }
        public RectTransform MarkerLayer { get; private set; }
        public RectTransform HighlightLayer { get; private set; }
        public int GridSize { get; private set; }
        public float CellSize { get; private set; }

        /// <summary>When false, taps are ignored (e.g. own board during battle).</summary>
        public bool Interactive { get; set; } = true;

        public static BoardView Create(Transform parent, string name, int gridSize, float size, bool labels)
        {
            RectTransform rect = Ui.Rect(name, parent);
            rect.sizeDelta = new Vector2(size, size);
            var view = rect.gameObject.AddComponent<BoardView>();
            view.Build(rect, gridSize, size, labels);
            return view;
        }

        private void Build(RectTransform rect, int gridSize, float size, bool labels)
        {
            Rect = rect;
            GridSize = gridSize;
            float label = labels ? size * 0.055f : 0f;
            float pad = size * 0.018f;
            CellSize = (size - label - pad * 2f) / gridSize;
            float gridLength = CellSize * gridSize;

            Image frame = Ui.Panel("Frame", rect, Palette.Frame.WithAlpha(0.85f), size * 0.04f);
            frame.rectTransform.Stretch();

            Grid = Ui.Rect("Grid", rect);
            Grid.anchorMin = Grid.anchorMax = new Vector2(0f, 1f);
            Grid.pivot = new Vector2(0f, 1f);
            Grid.sizeDelta = new Vector2(gridLength, gridLength);
            Grid.anchoredPosition = new Vector2(pad + label, -(pad + label));

            // Animated sea under everything; it also catches taps for the whole grid.
            Image sea = Ui.Image("Sea", Grid, Sprites.White, Color.white, raycast: true);
            sea.rectTransform.Stretch();
            var seaMaterial = Resources.Load<Material>("Materials/Sea");
            if (seaMaterial != null)
            {
                sea.material = seaMaterial;
            }
            else
            {
                sea.color = Palette.Water;
            }

            Image lines = Ui.Image("Lines", Grid, Sprites.GridLines(gridSize), Palette.GridLine.WithAlpha(0.16f));
            lines.rectTransform.Stretch();

            float gap = Mathf.Max(1.5f, CellSize * 0.045f);
            _cells = new Image[gridSize, gridSize];
            _markers = new Image[gridSize, gridSize];
            _highlights = new Image[gridSize, gridSize];
            _markerKinds = new MarkerKind[gridSize, gridSize];
            for (int y = 0; y < gridSize; y++)
            {
                for (int x = 0; x < gridSize; x++)
                {
                    Image cell = Ui.Image("Cell", Grid, Sprites.White, Color.clear);
                    RectTransform r = cell.rectTransform;
                    r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
                    r.pivot = new Vector2(0f, 1f);
                    r.sizeDelta = new Vector2(CellSize - gap, CellSize - gap);
                    r.anchoredPosition = new Vector2(x * CellSize + gap / 2f, -(y * CellSize + gap / 2f));
                    _cells[x, y] = cell;
                }
            }

            ShipLayer = Layer("Ships");
            MarkerLayer = Layer("Markers");
            HighlightLayer = Layer("Highlights");

            _pressed = Ui.Image("Pressed", HighlightLayer, Sprites.White, Palette.White.WithAlpha(0.18f));
            _pressed.rectTransform.anchorMin = _pressed.rectTransform.anchorMax = new Vector2(0f, 1f);
            _pressed.rectTransform.sizeDelta = new Vector2(CellSize - gap, CellSize - gap);
            _pressed.gameObject.SetActive(false);

            if (labels)
            {
                float fontSize = Mathf.Min(label * 0.62f, CellSize * 0.4f);
                for (int i = 0; i < gridSize; i++)
                {
                    TextMeshProUGUI column = Ui.Text("Col", rect, ((char)('A' + i)).ToString(), fontSize, Palette.TextDim, TextAlignmentOptions.Center, bold: true);
                    column.rectTransform.Place(new Vector2(0f, 1f), new Vector2(pad + label + (i + 0.5f) * CellSize, -(pad + label * 0.5f)), new Vector2(CellSize, label), new Vector2(0.5f, 0.5f));
                    TextMeshProUGUI row = Ui.Text("Row", rect, (i + 1).ToString(), fontSize, Palette.TextDim, TextAlignmentOptions.Center, bold: true);
                    row.rectTransform.Place(new Vector2(0f, 1f), new Vector2(pad + label * 0.5f, -(pad + label + (i + 0.5f) * CellSize)), new Vector2(label, CellSize), new Vector2(0.5f, 0.5f));
                }
            }
        }

        private RectTransform Layer(string name)
        {
            RectTransform layer = Ui.Rect(name, Grid);
            layer.anchorMin = layer.anchorMax = new Vector2(0f, 1f);
            layer.pivot = new Vector2(0f, 1f);
            layer.sizeDelta = Grid.sizeDelta;
            layer.anchoredPosition = Vector2.zero;
            return layer;
        }

        // ---------- coordinates ----------

        /// <summary>Centre of a cell in <see cref="Grid"/>-local space.</summary>
        public Vector2 CellCenterLocal(Coord cell) => new Vector2((cell.X + 0.5f) * CellSize, -(cell.Y + 0.5f) * CellSize);

        /// <summary>Top-left corner of a cell in <see cref="Grid"/>-local space (where a ship with this origin goes).</summary>
        public Vector2 CellCornerLocal(Coord cell) => new Vector2(cell.X * CellSize, -cell.Y * CellSize);

        public Vector3 CellCenterWorld(Coord cell) => Grid.TransformPoint(CellCenterLocal(cell));

        /// <summary>Cell under a world-space point; may be outside the grid.</summary>
        public Coord CellFromWorld(Vector3 world)
        {
            Vector3 local = Grid.InverseTransformPoint(world);
            return new Coord(Mathf.FloorToInt(local.x / CellSize), Mathf.FloorToInt(-local.y / CellSize));
        }

        public bool TryGetCell(Vector2 screenPosition, Camera eventCamera, out Coord cell)
        {
            cell = default;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Grid, screenPosition, eventCamera, out Vector2 local))
            {
                return false;
            }

            cell = new Coord(Mathf.FloorToInt(local.x / CellSize), Mathf.FloorToInt(-local.y / CellSize));
            return cell.IsInside(GridSize);
        }

        // ---------- input ----------

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Interactive || !TryGetCell(eventData.position, eventData.pressEventCamera, out Coord cell))
            {
                return;
            }

            _pressedCell = cell;
            _pressed.gameObject.SetActive(true);
            _pressed.rectTransform.anchoredPosition = CellCenterLocal(cell);
            _pressed.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed.gameObject.SetActive(false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!Interactive || !TryGetCell(eventData.position, eventData.pressEventCamera, out Coord cell))
            {
                return;
            }

            // Ignore drags that end on a different cell than they started.
            if (_pressedCell.HasValue && _pressedCell.Value != cell)
            {
                return;
            }

            CellTapped?.Invoke(cell);
        }

        // ---------- highlights ----------

        public void ShowPreview(IReadOnlyList<Coord> cells, bool valid)
        {
            ClearPreview();
            Color color = valid ? Palette.ValidPreview : Palette.InvalidPreview;
            foreach (Coord cell in cells)
            {
                if (!cell.IsInside(GridSize))
                {
                    continue;
                }

                Image highlight = _highlights[cell.X, cell.Y];
                if (highlight == null)
                {
                    highlight = Ui.Image("Preview", HighlightLayer, Sprites.White, color);
                    RectTransform r = highlight.rectTransform;
                    r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
                    r.pivot = new Vector2(0.5f, 0.5f);
                    r.sizeDelta = new Vector2(CellSize, CellSize) * 0.94f;
                    r.anchoredPosition = CellCenterLocal(cell);
                    _highlights[cell.X, cell.Y] = highlight;
                }

                highlight.color = color;
                highlight.gameObject.SetActive(true);
            }
        }

        public void ClearPreview()
        {
            foreach (Image highlight in _highlights)
            {
                if (highlight != null)
                {
                    highlight.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Soft pulse over a cell, e.g. to hint a valid target.</summary>
        public void FlashCell(Coord cell, Color color)
        {
            if (!cell.IsInside(GridSize))
            {
                return;
            }

            Image flash = Ui.Image("Flash", HighlightLayer, Sprites.White, color);
            RectTransform r = flash.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.sizeDelta = new Vector2(CellSize, CellSize);
            r.anchoredPosition = CellCenterLocal(cell);
            flash.TweenColor(color.WithAlpha(0f), 0.35f, Ease.OutQuad, () => Destroy(flash.gameObject));
        }

        // ---------- markers ----------

        public MarkerKind GetMarker(Coord cell) => _markerKinds[cell.X, cell.Y];

        public void SetMarker(Coord cell, MarkerKind kind, bool animate)
        {
            if (!cell.IsInside(GridSize) || _markerKinds[cell.X, cell.Y] == kind)
            {
                return;
            }

            // A cleared cell never overrides real shot information.
            if (kind == MarkerKind.Cleared && _markerKinds[cell.X, cell.Y] != MarkerKind.None)
            {
                return;
            }

            _markerKinds[cell.X, cell.Y] = kind;
            if (_markers[cell.X, cell.Y] != null)
            {
                Destroy(_markers[cell.X, cell.Y].gameObject);
                _markers[cell.X, cell.Y] = null;
            }

            Image cellImage = _cells[cell.X, cell.Y];
            switch (kind)
            {
                case MarkerKind.Hit:
                    cellImage.color = Palette.HitDark.WithAlpha(0.35f);
                    break;
                case MarkerKind.Sunk:
                    cellImage.color = Palette.SunkCell.WithAlpha(0.5f);
                    break;
                case MarkerKind.Miss:
                    cellImage.color = Palette.Frame.WithAlpha(0.16f);
                    break;
                default:
                    cellImage.color = Color.clear;
                    break;
            }

            if (kind == MarkerKind.None)
            {
                return;
            }

            RectTransform marker = Ui.Rect("Marker", MarkerLayer);
            marker.anchorMin = marker.anchorMax = new Vector2(0f, 1f);
            marker.pivot = new Vector2(0.5f, 0.5f);
            marker.anchoredPosition = CellCenterLocal(cell);
            marker.sizeDelta = new Vector2(CellSize, CellSize);
            Image root = marker.gameObject.AddComponent<Image>();
            root.color = Color.clear;
            root.raycastTarget = false;
            _markers[cell.X, cell.Y] = root;

            switch (kind)
            {
                case MarkerKind.Miss:
                {
                    Image ring = Ui.Image("Ripple", marker, Sprites.Ring, Palette.Miss.WithAlpha(0.5f));
                    ring.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CellSize, CellSize) * 0.62f);
                    Dot(marker, CellSize * 0.2f, Palette.Miss);
                    break;
                }
                case MarkerKind.Cleared:
                    Dot(marker, CellSize * 0.16f, Palette.Miss.WithAlpha(0.5f));
                    break;
                case MarkerKind.Hit:
                {
                    Burn(marker, CellSize, onFire: true);
                    break;
                }

                case MarkerKind.Sunk:
                {
                    Burn(marker, CellSize, onFire: false);
                    break;
                }
            }

            if (animate)
            {
                marker.localScale = Vector3.zero;
                marker.TweenScale(1f, 0.28f, Ease.OutBack);
            }
        }

        /// <summary>Damage on a cell: a scorch mark, plus (while the ship still floats) licking flames and rising smoke.</summary>
        private static void Burn(RectTransform marker, float cell, bool onFire)
        {
            Image soot = Ui.Image("Soot", marker, Sprites.SoftCircle, new Color(0.05f, 0.03f, 0.03f, onFire ? 0.8f : 0.65f));
            soot.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cell, cell) * 0.95f);
            Image scorch = Ui.Image("Scorch", marker, Sprites.Cross, Palette.Hit.WithAlpha(onFire ? 0.85f : 0.55f));
            scorch.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cell, cell) * 0.46f);

            if (onFire)
            {
                Image glow = Ui.Image("Glow", marker, Sprites.SoftCircle, Palette.Fire.WithAlpha(0.55f));
                glow.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cell, cell) * 1.15f);
                glow.gameObject.AddComponent<Flicker>();

                Image outer = Ui.Image("FlameOuter", marker, Sprites.Flame, Palette.Fire);
                outer.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -cell * 0.1f), new Vector2(cell * 0.46f, cell * 0.69f), new Vector2(0.5f, 0.1f));
                Image inner = Ui.Image("FlameInner", marker, Sprites.Flame, Palette.Gold);
                inner.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -cell * 0.1f), new Vector2(cell * 0.26f, cell * 0.42f), new Vector2(0.5f, 0.1f));
                float seed = UnityEngine.Random.value * 10f;
                TweenRunner.Run(1e6f, t =>
                {
                    float n = Mathf.PerlinNoise(Time.time * 6f, seed);
                    float m = Mathf.PerlinNoise(seed, Time.time * 7f);
                    outer.rectTransform.localScale = new Vector3(0.85f + m * 0.3f, 0.8f + n * 0.5f, 1f);
                    inner.rectTransform.localScale = new Vector3(0.85f + n * 0.3f, 0.8f + m * 0.5f, 1f);
                    outer.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (n - 0.5f) * 14f);
                }, Ease.Linear, null, marker);
            }

            // Two smoke puffs, half a cycle apart, drifting up and fading (cheap: one loop per burning cell).
            Image smokeA = Ui.Image("SmokeA", marker, Sprites.SoftCircle, Color.clear);
            Image smokeB = Ui.Image("SmokeB", marker, Sprites.SoftCircle, Color.clear);
            float offset = UnityEngine.Random.value * 3f;
            float alpha = onFire ? 0.4f : 0.3f;
            TweenRunner.Run(1e6f, t =>
            {
                Smoke(smokeA, cell, ((Time.time + offset) % 2.4f) / 2.4f, alpha);
                Smoke(smokeB, cell, ((Time.time + offset + 1.2f) % 2.4f) / 2.4f, alpha);
            }, Ease.Linear, null, marker);
        }

        private static void Smoke(Image puff, float cell, float p, float maxAlpha)
        {
            RectTransform r = puff.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(cell, cell) * (0.35f + p * 0.5f);
            r.anchoredPosition = new Vector2(Mathf.Sin(p * 5f) * cell * 0.08f, cell * (0.1f + p * 0.75f));
            puff.color = new Color(0.16f, 0.17f, 0.2f, maxAlpha * Mathf.Sin(p * Mathf.PI));
        }

        private static void Dot(RectTransform parent, float size, Color color)
        {
            Image dot = Ui.Image("Dot", parent, Sprites.Circle, color);
            dot.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
        }

        /// <summary>Paints every known cell from a knowledge grid without animation (initial state / resume).</summary>
        public void ShowKnowledge(ShotKnowledge knowledge)
        {
            for (int y = 0; y < GridSize; y++)
            {
                for (int x = 0; x < GridSize; x++)
                {
                    var cell = new Coord(x, y);
                    SetMarker(cell, ToMarker(knowledge[cell]), animate: false);
                }
            }
        }

        public static MarkerKind ToMarker(CellKnowledge knowledge)
        {
            switch (knowledge)
            {
                case CellKnowledge.Miss: return MarkerKind.Miss;
                case CellKnowledge.Hit: return MarkerKind.Hit;
                case CellKnowledge.Sunk: return MarkerKind.Sunk;
                case CellKnowledge.Cleared: return MarkerKind.Cleared;
                default: return MarkerKind.None;
            }
        }

        // ---------- ships ----------

        public ShipView AddShip(Ship ship, bool raycast)
        {
            ShipView view = ShipView.Create(ShipLayer, ship.Type, CellSize, ship.Orientation, raycast);
            view.Rect.anchoredPosition = CellCornerLocal(ship.Origin);
            return view;
        }
    }
}
