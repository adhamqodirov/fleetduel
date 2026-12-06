using System;
using System.Threading;
using FleetDuel.Application;
using FleetDuel.Infrastructure;
using FleetDuel.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleetDuel.Presentation.Screens
{
    /// <summary>
    /// Online entry point: quick match, "create a room for a friend" (shows a code) and "join by code".
    /// Every network step can be cancelled, and any failure ends in a friendly message instead of a frozen screen.
    /// </summary>
    public sealed class MatchmakingScreen : ScreenBase
    {
        private enum Mode
        {
            Connecting,
            Choice,
            Searching,
            Room,
            Join,
            Found
        }

        private RectTransform _choice;
        private RectTransform _busy;
        private RectTransform _join;
        private TextMeshProUGUI _status;
        private TextMeshProUGUI _code;
        private TextMeshProUGUI _codeCaption;
        private TMP_InputField _input;
        private CancellationTokenSource _cts;
        private Mode _mode;
        private string _statusKey;

        private OnlineClient Online => App.Services.Online;

        public void Build()
        {
            Button back = Ui.IconButton("Back", Root, 110f, Ui.DrawBackIcon, OnBack);
            back.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(110f, 110f), new Vector2(0f, 1f));

            TextMeshProUGUI title = Ui.Text("Title", Root, "", 64f, Palette.Sand, TextAlignmentOptions.Center, bold: true).Localize("online.title");
            title.characterSpacing = 6f;
            title.enableAutoSizing = true;
            title.fontSizeMax = 64f;
            title.fontSizeMin = 36f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(60f, -95f), new Vector2(760f, 90f), new Vector2(0.5f, 0.5f));

            BuildChoice();
            BuildBusy();
            BuildJoin();
            SetMode(Mode.Connecting);
            Connect();
        }

        // ---------- layout ----------

        private void BuildChoice()
        {
            _choice = Ui.Rect("Choice", Root);
            _choice.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(780f, 900f), new Vector2(0.5f, 0.5f));
            var layout = _choice.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 36f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            Ui.Button("Quick", _choice, "", ButtonStyle.Primary, new Vector2(760f, 200f), StartQuick, 60f).Localize("online.quick");

            TextMeshProUGUI friend = Ui.Text("Friend", _choice, "", 38f, Palette.TextDim, TextAlignmentOptions.Center, bold: true).Localize("online.friend");
            friend.characterSpacing = 6f;
            friend.rectTransform.sizeDelta = new Vector2(760f, 90f);

            Ui.Button("Create", _choice, "", ButtonStyle.Secondary, new Vector2(760f, 150f), CreateRoom, 48f).Localize("online.create");
            Ui.Button("Join", _choice, "", ButtonStyle.Secondary, new Vector2(760f, 150f), () => SetMode(Mode.Join), 48f).Localize("online.join");
        }

        private void BuildBusy()
        {
            _busy = Ui.Rect("Busy", Root).Stretch();

            RectTransform radar = Ui.Rect("Radar", _busy);
            radar.Place(new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(620f, 620f), new Vector2(0.5f, 0.5f));
            Image core = Ui.Image("Core", radar, Sprites.SoftCircle, Palette.Teal.WithAlpha(0.45f));
            core.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 260f));
            Image dot = Ui.Image("Dot", radar, Sprites.Circle, Palette.Teal);
            dot.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));

            var rings = new Image[3];
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i] = Ui.Image("Ring" + i, radar, Sprites.Ring, Palette.Teal);
                rings[i].rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 620f));
            }

            TweenRunner.Run(1e6f, t =>
            {
                for (int i = 0; i < rings.Length; i++)
                {
                    float phase = Mathf.Repeat(Time.time * 0.45f + i / (float)rings.Length, 1f);
                    rings[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.15f, 1f, phase);
                    rings[i].color = Palette.Teal.WithAlpha((1f - phase) * 0.8f);
                }

                UpdateStatusText();
            }, Ease.Linear, null, radar);

            _status = Ui.Text("Status", _busy, string.Empty, 46f, Palette.Sand, TextAlignmentOptions.Center, bold: true);
            _status.rectTransform.Place(new Vector2(0.5f, 0.62f), new Vector2(0f, -400f), new Vector2(960f, 70f), new Vector2(0.5f, 0.5f));

            _codeCaption = Ui.Text("CodeCaption", _busy, "", 34f, Palette.TextDim).Localize("online.shareCode");
            _codeCaption.rectTransform.Place(new Vector2(0.5f, 0.62f), new Vector2(0f, -490f), new Vector2(960f, 50f), new Vector2(0.5f, 0.5f));
            _code = Ui.Text("Code", _busy, string.Empty, 130f, Palette.Gold, TextAlignmentOptions.Center, bold: true);
            _code.characterSpacing = 18f;
            _code.rectTransform.Place(new Vector2(0.5f, 0.62f), new Vector2(0f, -610f), new Vector2(960f, 160f), new Vector2(0.5f, 0.5f));

            Button cancel = Ui.Button("Cancel", _busy, "", ButtonStyle.Ghost, new Vector2(760f, 130f), Cancel).Localize("common.cancel");
            cancel.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(760f, 130f), new Vector2(0.5f, 0f));
        }

        private void BuildJoin()
        {
            _join = Ui.Rect("Join", Root).Stretch();

            TextMeshProUGUI prompt = Ui.Text("Prompt", _join, "", 42f, Palette.Sand, TextAlignmentOptions.Center).Localize("online.enterCode");
            prompt.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -380f), new Vector2(960f, 60f), new Vector2(0.5f, 0.5f));

            Image field = Ui.Panel("Field", _join, Palette.PanelLight, 44f, raycast: true);
            field.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -470f), new Vector2(760f, 160f), new Vector2(0.5f, 1f));
            RectTransform area = Ui.Rect("TextArea", field.rectTransform).Stretch(30f, 10f, 30f, 10f);
            area.gameObject.AddComponent<RectMask2D>();

            TextMeshProUGUI text = Ui.Text("Text", area, string.Empty, 88f, Palette.Sand, TextAlignmentOptions.Center, bold: true);
            text.characterSpacing = 14f;
            text.rectTransform.Stretch();
            TextMeshProUGUI placeholder = Ui.Text("Placeholder", area, "", 56f, Palette.TextDim.WithAlpha(0.55f), TextAlignmentOptions.Center, bold: true).Localize("online.codeHint");
            placeholder.characterSpacing = 14f;
            placeholder.rectTransform.Stretch();

            _input = field.gameObject.AddComponent<TMP_InputField>();
            _input.textViewport = area;
            _input.textComponent = text;
            _input.placeholder = placeholder;
            _input.characterLimit = 8;
            _input.lineType = TMP_InputField.LineType.SingleLine;
            _input.contentType = TMP_InputField.ContentType.Alphanumeric;
            _input.richText = false;
            _input.caretColor = Palette.Teal;
            _input.selectionColor = Palette.Teal.WithAlpha(0.35f);
            _input.onValidateInput += (_, __, c) => char.ToUpperInvariant(c);
            _input.onSubmit.AddListener(_ => JoinRoom());

            Button go = Ui.Button("Go", _join, "", ButtonStyle.Primary, new Vector2(760f, 150f), JoinRoom, 54f).Localize("online.join.go");
            go.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(0f, -690f), new Vector2(760f, 150f), new Vector2(0.5f, 1f));

            Button cancel = Ui.Button("Cancel", _join, "", ButtonStyle.Ghost, new Vector2(760f, 130f), Cancel).Localize("common.back");
            cancel.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(760f, 130f), new Vector2(0.5f, 0f));
        }

        // ---------- state ----------

        private void SetMode(Mode mode, string statusKey = null)
        {
            _mode = mode;
            _choice.gameObject.SetActive(mode == Mode.Choice);
            _join.gameObject.SetActive(mode == Mode.Join);
            _busy.gameObject.SetActive(mode == Mode.Connecting || mode == Mode.Searching || mode == Mode.Room || mode == Mode.Found);

            _statusKey = statusKey ?? DefaultStatus(mode);
            bool showCode = mode == Mode.Room;
            _code.gameObject.SetActive(showCode);
            _codeCaption.gameObject.SetActive(showCode);
            if (!showCode)
            {
                _code.text = string.Empty;
            }

            UpdateStatusText();
        }

        private static string DefaultStatus(Mode mode)
        {
            switch (mode)
            {
                case Mode.Searching:
                    return "online.searching";
                case Mode.Room:
                    return "online.waitingFriend";
                case Mode.Found:
                    return "online.found";
                default:
                    return "online.connecting";
            }
        }

        private void UpdateStatusText()
        {
            if (_status == null || _statusKey == null)
            {
                return;
            }

            string text = Loc.T(_statusKey);
            if (_mode != Mode.Found)
            {
                text += new string('.', 1 + (int)(Time.time * 2f) % 3);
            }

            _status.text = text;
        }

        protected override void OnLanguageChanged() => UpdateStatusText();

        // ---------- flows ----------

        private async void Connect()
        {
            bool ready = await Online.EnsureReadyAsync();
            if (this == null)
            {
                return;
            }

            if (!ready)
            {
                App.ShowToast(Loc.T("online.err.unavailable"), Palette.Hit);
                App.ShowMenu();
                return;
            }

            SetMode(Mode.Choice);
        }

        private CancellationToken BeginOperation()
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            return _cts.Token;
        }

        private async void StartQuick()
        {
            CancellationToken token = BeginOperation();
            SetMode(Mode.Searching);
            try
            {
                string lobbyId = await Online.QuickMatchAsync(token);
                if (this == null || token.IsCancellationRequested)
                {
                    return;
                }

                if (lobbyId == null)
                {
                    SetMode(Mode.Choice);
                    return;
                }

                Found(lobbyId);
            }
            catch (Exception exception)
            {
                Fail(exception, token);
            }
        }

        private async void CreateRoom()
        {
            CancellationToken token = BeginOperation();
            SetMode(Mode.Room, "online.connecting");
            try
            {
                RoomInfo room = await Online.CreateRoomAsync();
                if (this == null || token.IsCancellationRequested)
                {
                    _ = Online.ReleaseLobbyAsync(room.LobbyId);
                    return;
                }

                _code.text = room.Code;
                SetMode(Mode.Room);
                _code.text = room.Code;
                _code.rectTransform.localScale = Vector3.one * 0.6f;
                _code.rectTransform.TweenScale(1f, 0.4f, Ease.OutBack);

                bool joined = await Online.WaitForGuestAsync(room.LobbyId, token);
                if (this == null || token.IsCancellationRequested)
                {
                    return;
                }

                if (!joined)
                {
                    SetMode(Mode.Choice);
                    return;
                }

                Found(room.LobbyId);
            }
            catch (Exception exception)
            {
                Fail(exception, token);
            }
        }

        private async void JoinRoom()
        {
            if (_mode != Mode.Join)
            {
                return;
            }

            string code = _input.text;
            if (string.IsNullOrWhiteSpace(code))
            {
                ((RectTransform)_input.transform).Wiggle(14f, 0.3f);
                return;
            }

            CancellationToken token = BeginOperation();
            SetMode(Mode.Searching, "online.connecting");
            try
            {
                string lobbyId = await Online.JoinRoomAsync(code);
                if (this == null || token.IsCancellationRequested)
                {
                    return;
                }

                Found(lobbyId);
            }
            catch (JoinRoomException exception)
            {
                if (this == null || token.IsCancellationRequested)
                {
                    return;
                }

                string key = exception.Failure == JoinFailure.InvalidCode ? "online.err.codeInvalid"
                    : exception.Failure == JoinFailure.RoomFull ? "online.err.codeFull"
                    : "online.err.unavailable";
                App.ShowToast(Loc.T(key), Palette.Hit);
                SetMode(Mode.Join);
            }
            catch (Exception exception)
            {
                Fail(exception, token);
            }
        }

        private void Found(string lobbyId)
        {
            SetMode(Mode.Found);
            App.Feedback(SoundId.Win, HapticStrength.Medium, 0.5f);
            TweenRunner.Delay(0.7f, () => App.StartOnlineMatch(lobbyId), this);
        }

        private void Fail(Exception exception, CancellationToken token)
        {
            if (this == null || token.IsCancellationRequested)
            {
                return;
            }

            Debug.LogWarning("[Online] " + exception);
            App.ShowToast(Loc.T("online.err.unavailable"), Palette.Hit);
            SetMode(Mode.Choice);
        }

        private void Cancel()
        {
            if (_mode == Mode.Found)
            {
                return;
            }

            if (_mode == Mode.Choice || _mode == Mode.Connecting)
            {
                App.ShowMenu();
                return;
            }

            _cts?.Cancel();
            _cts = null;
            SetMode(Mode.Choice);
        }

        private void OnDestroy()
        {
            if (_mode != Mode.Found)
            {
                _cts?.Cancel();
            }
        }

        public override void OnBack() => Cancel();
    }
}
