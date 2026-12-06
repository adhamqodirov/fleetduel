using FleetDuel.Core;
using FleetDuel.Presentation.UI;
using UnityEngine;
using UnityEngine.UI;

namespace FleetDuel.Presentation.Board
{
    /// <summary>
    /// Visual ship: a painted top-down sprite (see <see cref="ShipSprites"/>) with a soft drop shadow. The root's pivot
    /// is its top-left corner (the ship's origin cell), so it can be positioned at (x * cell, -y * cell) inside a
    /// board's ship layer.
    /// </summary>
    public sealed class ShipView : MonoBehaviour
    {
        private static readonly Color SunkTint = new Color(0.52f, 0.4f, 0.44f, 1f);

        private RectTransform _body;
        private Image _hull;
        private Image _shadow;
        private float _cellSize;
        private bool _sunk;
        private float _tilt;

        public RectTransform Rect { get; private set; }
        public ShipType Type { get; private set; }
        public Orientation Orientation { get; private set; }
        public float CellSize => _cellSize;

        public static ShipView Create(Transform parent, ShipType type, float cellSize, Orientation orientation, bool raycast)
        {
            RectTransform rect = Ui.Rect(type.Name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);

            var view = rect.gameObject.AddComponent<ShipView>();
            view.Rect = rect;
            view.Type = type;

            view._body = Ui.Rect("Body", rect);
            view._body.anchorMin = view._body.anchorMax = new Vector2(0.5f, 0.5f);
            view._body.pivot = new Vector2(0.5f, 0.5f);

            Sprite sprite = ShipSprites.Get(type.Id, type.Length);
            view._shadow = Ui.Image("Shadow", view._body, sprite, new Color(0.02f, 0.06f, 0.14f, 0.4f));
            view._hull = Ui.Image("Hull", view._body, sprite, Color.white, raycast);

            view.SetLayout(cellSize, orientation);
            return view;
        }

        /// <summary>Resizes the ship for a cell size and orientation. The body is always drawn horizontally and rotated.</summary>
        public void SetLayout(float cellSize, Orientation orientation)
        {
            _cellSize = cellSize;
            Orientation = orientation;
            float length = Type.Length * cellSize;
            bool horizontal = orientation == Orientation.Horizontal;
            Rect.sizeDelta = horizontal ? new Vector2(length, cellSize) : new Vector2(cellSize, length);

            _body.sizeDelta = new Vector2(length, cellSize);
            _body.anchoredPosition = Vector2.zero;
            ApplyRotation(horizontal);

            _hull.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(length, cellSize));
            // The shadow falls down-right on the water (in screen space, whatever the ship's orientation).
            _shadow.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(length, cellSize) * 1.02f);
            UpdateShadowOffset(horizontal);
        }

        private void ApplyRotation(bool horizontal)
        {
            _body.localRotation = Quaternion.Euler(0f, 0f, (horizontal ? 0f : -90f) + _tilt);
        }

        private void UpdateShadowOffset(bool horizontal)
        {
            Vector2 screenOffset = new Vector2(1f, -1f) * _cellSize * 0.07f;
            // The body is rotated by -90 when vertical: convert the screen offset into the body's local space.
            _shadow.rectTransform.anchoredPosition = horizontal ? screenOffset : new Vector2(-screenOffset.y, screenOffset.x);
        }

        /// <summary>Wrecked look: darker, slightly tilted and smaller, with a faded shadow.</summary>
        public void SetSunk(bool sunk)
        {
            _sunk = sunk;
            _hull.color = sunk ? SunkTint : Color.white;
            _shadow.color = new Color(0.02f, 0.06f, 0.14f, sunk ? 0.18f : 0.4f);
            // Deterministic tilt from the type and cell so it looks natural but never flickers between redraws.
            _tilt = sunk ? ((Type.Length * 7 + Mathf.RoundToInt(Rect.anchoredPosition.x)) % 2 == 0 ? 3.5f : -3.5f) : 0f;
            _body.localScale = Vector3.one * (sunk ? 0.97f : 1f);
            ApplyRotation(Orientation == Orientation.Horizontal);
        }

        public bool IsSunk => _sunk;

        public CanvasGroup Group
        {
            get
            {
                if (!TryGetComponent(out CanvasGroup group))
                {
                    group = gameObject.AddComponent<CanvasGroup>();
                }

                return group;
            }
        }

        public void SetAlpha(float alpha)
        {
            // Not "??": Unity's destroyed/missing objects are fake-null and would slip through it.
            if (!TryGetComponent(out CanvasGroup group))
            {
                group = gameObject.AddComponent<CanvasGroup>();
            }

            group.alpha = alpha;
        }

        /// <summary>World position of the centre of the ship's first (origin) cell.</summary>
        public Vector3 FirstCellWorld() => Rect.TransformPoint(new Vector3(_cellSize * 0.5f, -_cellSize * 0.5f, 0f));
    }
}
