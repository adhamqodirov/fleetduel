using System.Collections.Generic;
using FleetDuel.Application;
using FleetDuel.Core;
using FleetDuel.Infrastructure;
using FleetDuel.Presentation.Board;
using FleetDuel.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FleetDuel.Presentation.Screens
{
    /// <summary>
    /// Fleet placement (GAME_DESIGN.md §4.1): drag ships from the dock onto the grid, tap a placed ship to rotate,
    /// invalid drops are shown red and snap back. Auto-place, Clear and Ready.
    /// </summary>
    public sealed class PlacementScreen : ScreenBase
    {
        private const float BoardSize = 960f;
        private const float DockCell = 70f;
        private const float DockGap = 44f;
        private const float DragLift = 110f;

        private readonly List<ShipView> _views = new List<ShipView>();
        private readonly Dictionary<ShipView, Ship> _placed = new Dictionary<ShipView, Ship>();
        private readonly Dictionary<ShipView, Vector2> _dockSlots = new Dictionary<ShipView, Vector2>();
        private readonly Dictionary<ShipView, Tween> _moves = new Dictionary<ShipView, Tween>();
        private readonly Dictionary<ShipView, Tween> _scales = new Dictionary<ShipView, Tween>();

        private IMatchSession _session;
        private RulesSettings _rules;
        private BoardView _board;
        private RectTransform _dock;
        private RectTransform _dragLayer;
        private Button _ready;
        private TextMeshProUGUI _status;
        private bool _submitting;
        private bool _dockHintShown;
        private bool _leaving;
        private RectTransform _waiting;
        private TextMeshProUGUI _subtitle;

        private ShipView _dragging;
        private Vector3 _grabLocal;
        private Ship _dragFrom;
        private Ship _candidate;
        private bool _candidateValid;
        private bool _candidateOverBoard;

        public void Build(IMatchSession session)
        {
            _session = session;
            _rules = session.View.Rules;

            Button back = Ui.IconButton("Back", Root, 110f, Ui.DrawBackIcon, OnBack);
            back.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(110f, 110f), new Vector2(0f, 1f));

            TextMeshProUGUI title = Ui.Text("Title", Root, "", 58f, Palette.Sand, TextAlignmentOptions.Center, bold: true).Localize("place.title");
            title.characterSpacing = 2f;
            title.enableAutoSizing = true;
            title.fontSizeMax = 58f;
            title.fontSizeMin = 36f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(40f, -95f), new Vector2(800f, 80f), new Vector2(0.5f, 0.5f));
            TextMeshProUGUI subtitle = Ui.Text("Subtitle", Root, "", 32f, Palette.TextDim);
            if (session is OnlineMatchSession)
            {
                _subtitle = subtitle;
                RefreshSubtitle();
            }
            else
            {
                subtitle.Localize("place.hint");
            }

            subtitle.enableAutoSizing = true;
            subtitle.fontSizeMax = 32f;
            subtitle.fontSizeMin = 20f;
            subtitle.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -185f), new Vector2(1000f, 50f), new Vector2(0.5f, 0.5f));

            _board = BoardView.Create(Root, "Board", _rules.GridSize, BoardSize, labels: true);
            _board.Rect.Place(new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(BoardSize, BoardSize), new Vector2(0.5f, 1f));
            _board.Interactive = false;

            _dock = Ui.Rect("Dock", Root);
            _dock.Place(new Vector2(0.5f, 1f), new Vector2(0f, -240f - BoardSize - 50f), new Vector2(BoardSize, DockCell * 2f + 44f), new Vector2(0.5f, 1f));

            _status = Ui.Text("Status", Root, string.Empty, 32f, Palette.TextDim);
            _status.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -240f - BoardSize - 50f - DockCell * 2f - 90f), new Vector2(900f, 50f), new Vector2(0.5f, 0.5f));

            RectTransform bar = Ui.Rect("Actions", Root);
            bar.Place(new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(980f, 140f), new Vector2(0.5f, 0f));
            Button auto = Ui.Button("Auto", bar, "", ButtonStyle.Secondary, new Vector2(270f, 140f), AutoPlace, 42f).Localize("place.auto");
            auto.GetComponent<RectTransform>().Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(270f, 140f), new Vector2(0f, 0.5f));
            Button clear = Ui.Button("Clear", bar, "", ButtonStyle.Ghost, new Vector2(250f, 140f), ClearAll, 42f).Localize("place.clear");
            clear.GetComponent<RectTransform>().Place(new Vector2(0f, 0.5f), new Vector2(295f, 0f), new Vector2(250f, 140f), new Vector2(0f, 0.5f));
            _ready = Ui.Button("Ready", bar, "", ButtonStyle.Primary, new Vector2(410f, 140f), OnReady, 50f).Localize("place.ready");
            _ready.GetComponent<RectTransform>().Place(new Vector2(1f, 0.5f), Vector2.zero, new Vector2(410f, 140f), new Vector2(1f, 0.5f));

            _dragLayer = Ui.Rect("DragLayer", Root).Stretch();

            CreateShips();
            UpdateStatus();

            if (session is OnlineMatchSession)
            {
                session.StateChanged += OnSessionChanged;
                if (session.View.Phase == MatchPhase.WaitingForOpponent)
                {
                    ShowWaiting();
                }
            }
        }

        private void OnDestroy()
        {
            if (_session != null)
            {
                _session.StateChanged -= OnSessionChanged;
            }
        }

        // Online: the opponent finished placing (battle starts) or left (match over) while we were here.
        // Online: "You vs Opponent" so players see who they face; the opponent's name may arrive after they joined.
        private void RefreshSubtitle()
        {
            if (_subtitle == null)
            {
                return;
            }

            string opponent = string.IsNullOrEmpty(_session.View.OpponentName) ? Loc.T("battle.opponent") : _session.View.OpponentName;
            _subtitle.text = Loc.F("battle.vs", App.Services.Settings.Current.PlayerName, opponent);
        }

        private void OnSessionChanged(MatchView view)
        {
            if (this == null || _leaving)
            {
                return;
            }

            RefreshSubtitle();

            if (view.Phase == MatchPhase.Battle)
            {
                _leaving = true;
                App.ShowBattle(_session);
            }
            else if (view.Phase == MatchPhase.Finished)
            {
                _leaving = true;
                App.ShowResult(_session);
            }
            else if (view.Phase == MatchPhase.WaitingForOpponent && _waiting == null)
            {
                ShowWaiting();
            }
        }

        private void ShowWaiting()
        {
            _ready.interactable = false;
            _waiting = Ui.Rect("Waiting", Root).Stretch();
            Image dim = Ui.Image("Dim", _waiting, Sprites.White, Palette.Dimmer, raycast: true);
            dim.rectTransform.Stretch();
            TextMeshProUGUI text = Ui.Text("Text", _waiting, "", 52f, Palette.Sand, TextAlignmentOptions.Center, bold: true);
            text.Localize("place.waiting");
            text.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 120f), new Vector2(0.5f, 0.5f));
            TweenRunner.Run(1e6f, t => text.alpha = 0.55f + 0.45f * Mathf.Sin(Time.time * 3f) * Mathf.Sin(Time.time * 3f), Ease.Linear, null, text);
        }

        // ---------- setup ----------

        private void CreateShips()
        {
            float scale = DockCell / _board.CellSize;
            float rowWidth = 0f;
            float y = 0f;
            var row = new List<ShipView>();

            foreach (ShipType type in _rules.Fleet)
            {
                ShipView view = ShipView.Create(_dock, type, _board.CellSize, Orientation.Horizontal, raycast: true);
                view.Rect.localScale = Vector3.one * scale;
                // Generous invisible touch pad around the (small) dock ship so a finger can grab it easily.
                Image pad = Ui.Image("TouchPad", view.Rect, Sprites.White, Color.clear, raycast: true);
                pad.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(type.Length * _board.CellSize + _board.CellSize * 0.5f, _board.CellSize * 1.7f), new Vector2(0.5f, 0.5f));
                pad.rectTransform.anchorMin = pad.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                ShipDragHandler handler = view.gameObject.AddComponent<ShipDragHandler>();
                handler.BeginDrag = OnBeginDrag;
                handler.Drag = OnDrag;
                handler.EndDrag = OnEndDrag;
                handler.Click = OnShipClicked;
                _views.Add(view);

                float width = type.Length * DockCell;
                if (row.Count > 0 && rowWidth + DockGap + width > BoardSize)
                {
                    LayoutDockRow(row, rowWidth, y);
                    row.Clear();
                    rowWidth = 0f;
                    y -= DockCell + 44f;
                }

                rowWidth += (row.Count > 0 ? DockGap : 0f) + width;
                row.Add(view);
            }

            LayoutDockRow(row, rowWidth, y);

            for (int i = 0; i < _views.Count; i++)
            {
                ShipView view = _views[i];
                view.Rect.anchoredPosition = _dockSlots[view];
                Vector3 target = view.Rect.localScale;
                view.Rect.localScale = Vector3.zero;
                view.Rect.TweenScale(target.x, 0.35f, Ease.OutBack, null, 0.15f + i * 0.06f);
            }
        }

        private void LayoutDockRow(List<ShipView> row, float rowWidth, float y)
        {
            float x = (BoardSize - rowWidth) / 2f;
            foreach (ShipView view in row)
            {
                _dockSlots[view] = new Vector2(x, y);
                x += view.Type.Length * DockCell + DockGap;
            }
        }

        // ---------- dragging ----------

        private void OnBeginDrag(ShipView view, PointerEventData eventData)
        {
            if (_submitting || _dragging != null)
            {
                return;
            }

            _dragging = view;
            KillMove(view);
            _dragFrom = _placed.TryGetValue(view, out Ship placed) ? placed : null;
            _placed.Remove(view);

            view.Rect.SetParent(_dragLayer, worldPositionStays: true);
            view.Rect.SetAsLastSibling();
            Vector3 pointer = PointerWorld(eventData);
            _grabLocal = view.Rect.InverseTransformPoint(pointer);
            _scales[view] = view.Rect.TweenScale(1.04f, 0.12f, Ease.OutQuad);
            App.Feedback(SoundId.Tap, HapticStrength.Light, 0.6f);
            OnDrag(view, eventData);
        }

        private void OnDrag(ShipView view, PointerEventData eventData)
        {
            if (view != _dragging)
            {
                return;
            }

            Vector3 pointer = PointerWorld(eventData);
            Vector3 lift = _dragLayer.TransformVector(new Vector3(0f, DragLift, 0f));
            view.Rect.position = pointer + lift - view.Rect.TransformVector(_grabLocal);

            Coord origin = _board.CellFromWorld(view.FirstCellWorld());
            _candidate = new Ship(view.Type, origin, view.Orientation);
            _candidateOverBoard = false;
            foreach (Coord cell in _candidate.Cells)
            {
                if (cell.IsInside(_rules.GridSize))
                {
                    _candidateOverBoard = true;
                    break;
                }
            }

            if (!_candidateOverBoard)
            {
                _candidateValid = false;
                _board.ClearPreview();
                return;
            }

            _candidateValid = PlacementValidator.CanPlace(_rules, _placed.Values, _candidate);
            _board.ShowPreview(_candidate.Cells, _candidateValid);
        }

        private void OnEndDrag(ShipView view, PointerEventData eventData)
        {
            if (view != _dragging)
            {
                return;
            }

            _dragging = null;
            _board.ClearPreview();

            if (_candidateValid)
            {
                PlaceOnBoard(view, _candidate, 0.16f, 0f);
                App.Feedback(SoundId.Place, HapticStrength.Light);
            }
            else if (_candidateOverBoard)
            {
                App.Feedback(SoundId.Invalid, HapticStrength.Medium);
                ReturnToPrevious(view);
            }
            else
            {
                // Dropped away from the grid: a placed ship goes back to the dock.
                ReturnToDock(view, 0f);
            }

            UpdateStatus();
        }

        private Vector3 PointerWorld(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToWorldPointInRectangle(_dragLayer, eventData.position, eventData.pressEventCamera, out Vector3 world);
            return world;
        }

        private void ReturnToPrevious(ShipView view)
        {
            if (_dragFrom != null)
            {
                PlaceOnBoard(view, _dragFrom, 0.25f, 0f);
            }
            else
            {
                ReturnToDock(view, 0f);
            }
        }

        // ---------- moves ----------

        private void PlaceOnBoard(ShipView view, Ship ship, float duration, float delay)
        {
            KillMove(view);
            view.Rect.SetParent(_board.ShipLayer, worldPositionStays: true);
            view.SetLayout(_board.CellSize, ship.Orientation);
            _placed[view] = ship;
            _moves[view] = view.Rect.TweenAnchoredPosition(_board.CellCornerLocal(ship.Origin), duration, Ease.OutCubic, null, delay);
            _scales[view] = view.Rect.TweenScale(1f, duration + 0.12f, Ease.OutBack, null, delay);
        }

        private void ReturnToDock(ShipView view, float delay)
        {
            KillMove(view);
            _placed.Remove(view);
            view.Rect.SetParent(_dock, worldPositionStays: true);
            view.SetLayout(_board.CellSize, Orientation.Horizontal);
            _moves[view] = view.Rect.TweenAnchoredPosition(_dockSlots[view], 0.3f, Ease.OutCubic, null, delay);
            _scales[view] = view.Rect.TweenScale(DockCell / _board.CellSize, 0.3f, Ease.OutCubic, null, delay);
        }

        private void KillMove(ShipView view)
        {
            if (_moves.TryGetValue(view, out Tween move))
            {
                move.Kill();
                _moves.Remove(view);
            }

            if (_scales.TryGetValue(view, out Tween scale))
            {
                scale.Kill();
                _scales.Remove(view);
            }
        }

        // ---------- rotation ----------

        private void OnShipClicked(ShipView view)
        {
            if (_submitting || _dragging != null)
            {
                return;
            }

            if (!_placed.TryGetValue(view, out Ship ship))
            {
                view.Rect.Punch(1.08f, 0.2f);
                if (!_dockHintShown)
                {
                    _dockHintShown = true;
                    App.ShowToast(Loc.T("place.dragHint"));
                }

                return;
            }

            var others = new List<Ship>();
            foreach (KeyValuePair<ShipView, Ship> pair in _placed)
            {
                if (pair.Key != view)
                {
                    others.Add(pair.Value);
                }
            }

            // Rotate around the origin; if it does not fit, slide it back along the new axis.
            Ship rotated = ship.Rotated();
            for (int shift = 0; shift < ship.Length; shift++)
            {
                Coord origin = rotated.Orientation == Orientation.Horizontal
                    ? rotated.Origin.Offset(-shift, 0)
                    : rotated.Origin.Offset(0, -shift);
                var candidate = new Ship(ship.Type, origin, rotated.Orientation);
                if (PlacementValidator.CanPlace(_rules, others, candidate))
                {
                    KillMove(view);
                    _placed[view] = candidate;
                    view.SetLayout(_board.CellSize, candidate.Orientation);
                    view.Rect.anchoredPosition = _board.CellCornerLocal(candidate.Origin);
                    view.Rect.Punch(1.1f, 0.22f);
                    App.Feedback(SoundId.Rotate, HapticStrength.Light);
                    return;
                }
            }

            _board.ShowPreview(rotated.Cells, valid: false);
            TweenRunner.Delay(0.35f, _board.ClearPreview, _board);
            view.Rect.Wiggle(10f, 0.3f);
            App.Feedback(SoundId.Invalid, HapticStrength.Medium);
        }

        // ---------- actions ----------

        private void AutoPlace()
        {
            if (_submitting || _dragging != null)
            {
                return;
            }

            FleetLayout layout = RandomFleetGenerator.Generate(_rules, new System.Random());
            var unused = new List<ShipView>(_views);
            for (int i = 0; i < layout.Ships.Count; i++)
            {
                Ship ship = layout.Ships[i];
                ShipView view = unused.Find(v => v.Type == ship.Type);
                unused.Remove(view);
                PlaceOnBoard(view, ship, 0.3f, i * 0.05f);
            }

            App.Feedback(SoundId.Place, HapticStrength.Light);
            UpdateStatus();
        }

        private void ClearAll()
        {
            if (_submitting || _dragging != null)
            {
                return;
            }

            int i = 0;
            foreach (ShipView view in _views)
            {
                if (_placed.ContainsKey(view))
                {
                    ReturnToDock(view, i++ * 0.04f);
                }
            }

            UpdateStatus();
        }

        private async void OnReady()
        {
            if (_submitting || _placed.Count != _views.Count)
            {
                return;
            }

            _submitting = true;
            var ships = new List<Ship>();
            foreach (ShipView view in _views)
            {
                ships.Add(_placed[view]);
            }

            bool accepted = await _session.SubmitFleetAsync(new FleetLayout(ships));
            if (this == null)
            {
                return;
            }

            if (accepted)
            {
                if (_session.View.Phase == MatchPhase.Battle)
                {
                    _leaving = true;
                    App.ShowBattle(_session);
                }
                else if (_session is OnlineMatchSession)
                {
                    ShowWaiting(); // the opponent is still placing; OnSessionChanged moves on
                }
                else
                {
                    _leaving = true;
                    App.ShowBattle(_session);
                }
            }
            else
            {
                _submitting = false;
                App.Feedback(SoundId.Invalid, HapticStrength.Medium);
                App.ShowToast(Loc.T("place.invalid"), Palette.Hit);
            }
        }

        private void UpdateStatus()
        {
            bool complete = _placed.Count == _views.Count;
            bool wasInteractable = _ready.interactable;
            _ready.interactable = complete;
            _status.text = complete ? Loc.T("place.complete") : Loc.F("place.status", _placed.Count, _views.Count);
            _status.color = complete ? Palette.Teal : Palette.TextDim;
            if (complete && !wasInteractable)
            {
                _ready.transform.Punch(1.12f, 0.3f);
            }
        }

        protected override void OnLanguageChanged()
        {
            UpdateStatus();
            RefreshSubtitle();
        }

        public override void OnBack() => App.ShowMenu();
    }
}
