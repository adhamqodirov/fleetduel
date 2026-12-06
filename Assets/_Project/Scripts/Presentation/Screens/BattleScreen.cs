using System.Collections.Generic;
using FleetDuel.Application;
using FleetDuel.Core;
using FleetDuel.Infrastructure;
using FleetDuel.Presentation.Board;
using FleetDuel.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleetDuel.Presentation.Screens
{
    /// <summary>
    /// Battle (GAME_DESIGN.md §4.2): enemy grid large on top, own grid small below. Shot results arrive from the
    /// session as events and are animated one at a time, so the board never shows a result before its shell lands.
    /// </summary>
    public sealed class BattleScreen : ScreenBase
    {
        private const float EnemyBoardSize = 960f;
        private const float OwnBoardSize = 500f;

        private readonly Queue<ShotEvent> _queue = new Queue<ShotEvent>();
        private readonly Dictionary<Coord, ShipView> _ownShipsByCell = new Dictionary<Coord, ShipView>();

        private IMatchSession _session;
        private MatchView _view;
        private BoardView _enemy;
        private BoardView _own;
        private Image _turnPill;
        private TextMeshProUGUI _turnLabel;
        private TextMeshProUGUI _hint;
        private TextMeshProUGUI _versus;
        private TextMeshProUGUI _stats;
        private bool _animating;
        private bool _firing;
        private bool _paused;
        private bool _finishHandled;
        private bool? _shownMyTurn;
        private Tween _turnColorTween;
        private float _hudClock;

        public void Build(IMatchSession session)
        {
            _session = session;
            _view = session.View;

            if (session is LocalMatchSession)
            {
                Button pause = Ui.IconButton("Pause", Root, 110f, Ui.DrawPauseIcon, OpenPause);
                pause.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(110f, 110f), new Vector2(0f, 1f));
            }

            _turnPill = Ui.Image("TurnPill", Root, Sprites.Circle, Palette.Teal).MakePill(96f);
            _turnPill.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(40f, -95f), new Vector2(520f, 96f), new Vector2(0.5f, 0.5f));
            _turnLabel = Ui.Text("Turn", _turnPill.rectTransform, string.Empty, 44f, Palette.TextDark, TextAlignmentOptions.Center, bold: true);
            _turnLabel.characterSpacing = 4f;
            _turnLabel.rectTransform.Stretch();

            _versus = Ui.Text("Opponent", Root, "", 30f, Palette.TextDim);
            _versus.enableAutoSizing = true;
            _versus.fontSizeMax = 30f;
            _versus.fontSizeMin = 20f;
            _versus.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(40f, -170f), new Vector2(760f, 44f), new Vector2(0.5f, 0.5f));

            _enemy = BoardView.Create(Root, "EnemyBoard", _view.Rules.GridSize, EnemyBoardSize, labels: true);
            _enemy.Rect.Place(new Vector2(0.5f, 1f), new Vector2(0f, -210f), new Vector2(EnemyBoardSize, EnemyBoardSize), new Vector2(0.5f, 1f));
            _enemy.CellTapped += OnEnemyCellTapped;

            _hint = Ui.Text("Hint", Root, string.Empty, 32f, Palette.TextDim);
            _hint.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -210f - EnemyBoardSize - 36f), new Vector2(900f, 50f), new Vector2(0.5f, 0.5f));

            RectTransform bottom = Ui.Rect("Bottom", Root);
            bottom.Place(new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(EnemyBoardSize, OwnBoardSize + 60f), new Vector2(0.5f, 0f));

            TextMeshProUGUI ownLabel = Ui.Text("OwnLabel", bottom, "", 30f, Palette.Teal, TextAlignmentOptions.Left, bold: true).Localize("battle.yourFleet");
            ownLabel.characterSpacing = 6f;
            ownLabel.rectTransform.Place(new Vector2(0f, 1f), new Vector2(10f, 0f), new Vector2(400f, 50f), new Vector2(0f, 1f));

            _own = BoardView.Create(bottom, "OwnBoard", _view.Rules.GridSize, OwnBoardSize, labels: false);
            _own.Rect.Place(new Vector2(0f, 0f), Vector2.zero, new Vector2(OwnBoardSize, OwnBoardSize), new Vector2(0f, 0f));
            _own.Interactive = false;

            Image statsPanel = Ui.Panel("Stats", bottom, Palette.Panel.WithAlpha(0.85f), 32f);
            statsPanel.rectTransform.Place(new Vector2(1f, 0f), Vector2.zero, new Vector2(EnemyBoardSize - OwnBoardSize - 30f, OwnBoardSize), new Vector2(1f, 0f));
            _stats = Ui.Text("StatsText", statsPanel.rectTransform, string.Empty, 34f, Palette.Sand, TextAlignmentOptions.TopLeft);
            _stats.rectTransform.Stretch(36f, 36f, 24f, 24f);
            _stats.lineSpacing = 18f;
            _stats.textWrappingMode = TextWrappingModes.Normal;

            if (_view.MyFleet != null)
            {
                foreach (Ship ship in _view.MyFleet.Ships)
                {
                    ShipView shipView = _own.AddShip(ship, raycast: false);
                    foreach (Coord cell in ship.Cells)
                    {
                        _ownShipsByCell[cell] = shipView;
                    }
                }
            }

            _enemy.ShowKnowledge(_view.EnemyGrid);
            _own.ShowKnowledge(_view.MyGrid);
            foreach (Ship sunk in _view.EnemyGrid.SunkShips)
            {
                RevealEnemyShip(sunk, animate: false);
            }

            foreach (Ship sunk in _view.MyGrid.SunkShips)
            {
                MarkOwnShipSunk(sunk);
            }

            _session.ShotResolved += OnShotResolved;
            _session.StateChanged += OnStateChanged;
            UpdateHud();
            CheckFinished();
        }

        private void OnDestroy()
        {
            if (_session != null)
            {
                _session.ShotResolved -= OnShotResolved;
                _session.StateChanged -= OnStateChanged;
            }
        }

        private void Update()
        {
            // Online: keep the turn countdown ticking even when no event arrives.
            if (!(_session is OnlineMatchSession) || _finishHandled)
            {
                return;
            }

            _hudClock += Time.unscaledDeltaTime;
            if (_hudClock >= 0.5f)
            {
                _hudClock = 0f;
                UpdateHud();
            }
        }

        private bool CanFire =>
            _view.Phase == MatchPhase.Battle && _view.IsMyTurn && !_animating && _queue.Count == 0 && !_firing && !_paused;

        // ---------- input ----------

        private async void OnEnemyCellTapped(Coord cell)
        {
            if (!CanFire)
            {
                if (_view.Phase == MatchPhase.Battle && !_view.IsMyTurn && !_animating)
                {
                    _turnPill.rectTransform.Wiggle(12f, 0.3f);
                    App.Feedback(SoundId.Invalid, null, 0.6f);
                }

                return;
            }

            if (!_view.EnemyGrid.CanTarget(cell))
            {
                _enemy.FlashCell(cell, Palette.InvalidPreview);
                App.Feedback(SoundId.Invalid, HapticStrength.Light, 0.6f);
                return;
            }

            _firing = true;
            _enemy.FlashCell(cell, Palette.White.WithAlpha(0.35f));
            bool accepted = await _session.FireAsync(cell);
            if (this == null)
            {
                return;
            }

            _firing = false;
            if (!accepted)
            {
                App.Feedback(SoundId.Invalid, null, 0.6f);
                UpdateHud();
            }
        }

        // ---------- session events ----------

        private void OnShotResolved(ShotEvent shot)
        {
            _queue.Enqueue(shot);
            if (!_animating)
            {
                PlayNext();
            }
        }

        private void OnStateChanged(MatchView view)
        {
            if (!_animating && _queue.Count == 0)
            {
                UpdateHud();
                CheckFinished();
            }
        }

        // ---------- animation queue ----------

        private void PlayNext()
        {
            if (this == null)
            {
                return;
            }

            if (_queue.Count == 0)
            {
                _animating = false;
                UpdateHud();
                CheckFinished();
                return;
            }

            _animating = true;
            UpdateHud();
            ShotEvent shot = _queue.Dequeue();
            BoardView board = shot.ByMe ? _enemy : _own;
            Vector3 to = board.CellCenterWorld(shot.Result.Target);
            Vector3 from = shot.ByMe
                ? _own.Rect.TransformPoint(_own.Rect.rect.center)
                : _enemy.Rect.TransformPoint(new Vector3(_enemy.Rect.rect.center.x, _enemy.Rect.rect.yMax + 120f, 0f));

            App.Feedback(SoundId.Fire, null, 0.55f, Random.Range(0.9f, 1.1f));
            App.Effects.Projectile(from, to, board.CellSize * 0.32f + 10f, shot.ByMe ? 0.38f : 0.45f, () => Impact(shot, board, to));
        }

        private void Impact(ShotEvent shot, BoardView board, Vector3 world)
        {
            if (this == null)
            {
                return;
            }

            float wait = 0.3f;
            try
            {
                wait = PlayImpact(shot, board, world);
            }
            catch (System.Exception exception)
            {
                // A broken effect must never stall the match: log it and keep the queue moving.
                Debug.LogException(exception);
            }

            TweenRunner.Delay(wait, PlayNext, this);
        }

        private float PlayImpact(ShotEvent shot, BoardView board, Vector3 world)
        {
            ShotResult result = shot.Result;
            float wait;
            switch (result.Kind)
            {
                case ShotResultKind.Miss:
                    board.SetMarker(result.Target, MarkerKind.Miss, animate: true);
                    App.Effects.Splash(world, board.CellSize);
                    App.Feedback(SoundId.Miss, null, 0.8f, Random.Range(0.95f, 1.08f));
                    wait = 0.3f;
                    break;

                case ShotResultKind.Hit:
                    board.SetMarker(result.Target, MarkerKind.Hit, animate: true);
                    App.Effects.Explosion(world, board.CellSize, big: false);
                    App.Effects.Shake(shot.ByMe ? 14f : 22f, 0.3f);
                    App.Feedback(SoundId.Hit, HapticStrength.Medium, 0.9f, Random.Range(0.95f, 1.05f));
                    wait = 0.4f;
                    break;

                case ShotResultKind.Sunk:
                    Sink(shot, board, world);
                    wait = 0.9f;
                    break;

                default:
                    wait = 0f;
                    break;
            }

            return wait;
        }

        private void Sink(ShotEvent shot, BoardView board, Vector3 world)
        {
            ShotResult result = shot.Result;
            Ship ship = result.SunkShip;
            foreach (Coord cell in ship.Cells)
            {
                board.SetMarker(cell, MarkerKind.Sunk, animate: cell == result.Target);
            }

            App.Effects.Explosion(world, board.CellSize, big: true);
            App.Effects.Shake(shot.ByMe ? 26f : 34f, 0.5f);
            App.Feedback(SoundId.Sunk, HapticStrength.Heavy);

            if (shot.ByMe)
            {
                RevealEnemyShip(ship, animate: true);
                App.ShowToast(Loc.F("battle.sunkEnemy", ShipName(ship.Type)), Palette.Teal);
            }
            else
            {
                MarkOwnShipSunk(ship);
                App.ShowToast(Loc.F("battle.sunkYours", ShipName(ship.Type)), Palette.Hit);
            }

            // Auto-mark the water around the wreck, rippling outward.
            for (int i = 0; i < result.SurroundingCells.Count; i++)
            {
                Coord cell = result.SurroundingCells[i];
                TweenRunner.Delay(0.25f + i * 0.025f, () => board.SetMarker(cell, MarkerKind.Cleared, animate: true), board);
            }
        }

        private void RevealEnemyShip(Ship ship, bool animate)
        {
            ShipView view = _enemy.AddShip(ship, raycast: false);
            view.SetSunk(true);
            view.transform.SetAsFirstSibling();
            if (animate)
            {
                view.SetAlpha(0f);
                view.Group.TweenAlpha(0.95f, 0.45f, Ease.OutQuad, null, 0.15f);
                view.Rect.localScale = Vector3.one * 1.15f;
                view.Rect.TweenScale(1f, 0.45f, Ease.OutBack, null, 0.15f);
            }
            else
            {
                view.SetAlpha(0.95f);
            }
        }

        private void MarkOwnShipSunk(Ship ship)
        {
            if (_ownShipsByCell.TryGetValue(ship.Origin, out ShipView view))
            {
                view.SetSunk(true);
            }
        }

        // ---------- HUD ----------

        internal static string PlayerDisplayName(App app) => app.Services.Settings.Current.PlayerName;

        internal static string ShipName(ShipType type) => Loc.T("ship." + type.Id);

        private string OpponentDisplayName()
        {
            string name = _view.OpponentName;
            if (string.IsNullOrEmpty(name))
            {
                return Loc.T("battle.opponent");
            }

            if (_session is LocalMatchSession)
            {
                return Loc.T(name.StartsWith("Rookie") ? "battle.botEasy" : "battle.bot");
            }

            return name;
        }

        protected override void OnLanguageChanged()
        {
            _shownMyTurn = null;
            UpdateHud();
        }

        private void UpdateHud()
        {
            if (this == null)
            {
                return;
            }

            _versus.text = Loc.F("battle.vs", PlayerDisplayName(App), OpponentDisplayName());
            bool finished = _view.Phase == MatchPhase.Finished;
            bool myTurn = !finished && _view.IsMyTurn && !_animating && _queue.Count == 0;
            bool theirTurn = !finished && !_view.IsMyTurn;
            _enemy.Interactive = !finished;

            if (finished)
            {
                SetTurn(null, Loc.T("battle.over"), Palette.Sand, Palette.TextDark);
                _hint.text = string.Empty;
            }
            else if (myTurn)
            {
                SetTurn(true, Loc.T("battle.yourTurn"), Palette.Teal, Palette.TextDark);
                _hint.text = Loc.T("battle.hintYours");
            }
            else if (theirTurn)
            {
                SetTurn(false, Loc.T("battle.enemyTurn"), Palette.Hit, Palette.White);
                _hint.text = Loc.F("battle.hintEnemy", OpponentDisplayName());
            }

            if (_session is OnlineMatchSession && !finished)
            {
                if (_view.IsReconnecting)
                {
                    _hint.text = Loc.T("battle.reconnecting");
                    _hint.color = Palette.Hit;
                }
                else
                {
                    _hint.color = Palette.TextDim;
                    int? left = _view.TurnSecondsLeft;
                    if (left.HasValue && _hint.text.Length > 0)
                    {
                        _hint.text += $"   -   {left.Value}s";
                    }
                }
            }

            int enemyShips = _view.Rules.Fleet.Count - _view.EnemyGrid.SunkShips.Count;
            int myShips = _view.Rules.Fleet.Count - _view.MyGrid.SunkShips.Count;
            int accuracy = Mathf.RoundToInt(_view.Accuracy * 100f);
            _stats.text =
                $"<color=#9FB3C8>{Loc.T("battle.shots")}</color>  {_view.ShotsFired}\n" +
                $"<color=#9FB3C8>{Loc.T("battle.hits")}</color>  {_view.Hits}\n" +
                $"<color=#9FB3C8>{Loc.T("battle.accuracy")}</color>  {(_view.ShotsFired == 0 ? "-" : accuracy + "%")}\n" +
                $"<color=#9FB3C8>{Loc.T("battle.enemyShips")}</color>  {enemyShips}\n" +
                $"<color=#9FB3C8>{Loc.T("battle.yourShips")}</color>  {myShips}";
        }

        private void SetTurn(bool? mine, string text, Color pill, Color label)
        {
            _turnLabel.text = text;
            _turnLabel.color = label;
            if (_shownMyTurn != mine)
            {
                _shownMyTurn = mine;
                _turnColorTween?.Kill();
                _turnColorTween = _turnPill.TweenColor(pill, 0.25f);
                _turnPill.transform.Punch(1.1f, 0.3f);
            }
        }

        private void CheckFinished()
        {
            if (_finishHandled || _view.Phase != MatchPhase.Finished || _animating || _queue.Count > 0)
            {
                return;
            }

            _finishHandled = true;
            _enemy.Interactive = false;
            TweenRunner.Delay(1.1f, () => App.ShowResult(_session), this);
        }

        // ---------- pause ----------

        private void OpenPause()
        {
            if (_finishHandled || App.HasPopup)
            {
                return;
            }

            if (!(_session is LocalMatchSession local))
            {
                // Online matches cannot be paused: leaving means forfeiting (ARCHITECTURE.md §7).
                App.OpenPopup<PausePopup>(new Vector2(800f, 680f), popup => popup.Build(
                    resume: null,
                    surrender: () => _ = _session.ForfeitAsync(),
                    message: Loc.T("pause.confirmOnline")));
                return;
            }

            _paused = true;
            local.SetPaused(true);
            App.OpenPopup<PausePopup>(new Vector2(800f, 620f), popup => popup.Build(
                resume: () =>
                {
                    _paused = false;
                    local.SetPaused(false);
                    UpdateHud();
                },
                surrender: () =>
                {
                    _paused = false;
                    local.SetPaused(false);
                    _ = _session.ForfeitAsync();
                }));
        }

        public override void OnBack() => OpenPause();
    }
}
