using FleetDuel.Core;
using FleetDuel.Presentation.UI;
using UnityEngine;
using UnityEngine.UI;

namespace FleetDuel.Presentation.Board
{
    /// <summary>
    /// Visual ship: a hull pill with a deck stripe and turrets. The root's pivot is its top-left corner (the
    /// ship's origin cell), so it can be positioned at (x * cell, -y * cell) inside a board's ship layer.
    /// </summary>
    public sealed class ShipView : MonoBehaviour
    {
        private RectTransform _body;
        private Image _hull;
        private Image _deck;
        private Image[] _turrets;
        private float _cellSize;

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

            view._hull = Ui.Image("Hull", view._body, Sprites.Circle, Palette.ShipHull, raycast);
            view._deck = Ui.Image("Deck", view._body, Sprites.Circle, Color.Lerp(Palette.ShipHull, Palette.ShipDeck, 0.45f));
            int turretCount = Mathf.Max(1, type.Length - 2);
            view._turrets = new Image[turretCount];
            for (int i = 0; i < turretCount; i++)
            {
                view._turrets[i] = Ui.Image("Turret", view._body, Sprites.Circle, Palette.ShipDeck);
            }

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
            _body.localRotation = horizontal ? Quaternion.identity : Quaternion.Euler(0f, 0f, -90f);

            float hullHeight = cellSize * 0.74f;
            _hull.MakePill(hullHeight);
            _hull.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(length - cellSize * 0.16f, hullHeight));

            float deckHeight = cellSize * 0.2f;
            _deck.MakePill(deckHeight);
            _deck.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(length - cellSize * 0.9f, deckHeight));

            float turret = cellSize * 0.36f;
            for (int i = 0; i < _turrets.Length; i++)
            {
                // Turrets sit on the inner cells; a 2-cell ship gets one in the middle.
                float x = _turrets.Length == 1 && Type.Length <= 2
                    ? 0f
                    : (i + 1.5f - Type.Length / 2f) * cellSize;
                _turrets[i].rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(turret, turret));
            }
        }

        public void SetColors(Color hull, Color deck)
        {
            _hull.color = hull;
            foreach (Image turret in _turrets)
            {
                turret.color = deck;
            }

            _deck.color = Color.Lerp(hull, deck, 0.45f);
        }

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
