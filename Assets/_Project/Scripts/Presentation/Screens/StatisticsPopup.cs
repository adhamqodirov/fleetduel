using FleetDuel.Application;
using FleetDuel.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleetDuel.Presentation.Screens
{
    public sealed class StatisticsPopup : PopupBase
    {
        private RectTransform _content;
        private bool _confirmReset;
        private Button _reset;

        public void Build()
        {
            TextMeshProUGUI title = Ui.Text("Title", Panel, "", 64f, Palette.Sand, TextAlignmentOptions.Center, bold: true).Localize("stats.title");
            title.characterSpacing = 6f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(800f, 90f), new Vector2(0.5f, 0.5f));

            _content = Ui.Rect("Content", Panel);
            _content.Stretch(60f, 170f, 60f, 260f);
            Fill();

            _reset = Ui.Button("Reset", Panel, "", ButtonStyle.Ghost, new Vector2(300f, 110f), OnReset, 38f).Localize("stats.reset");
            _reset.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(-190f, 100f), new Vector2(300f, 110f), new Vector2(0.5f, 0.5f));
            Button close = Ui.Button("Close", Panel, "", ButtonStyle.Primary, new Vector2(400f, 120f), Close).Localize("common.done");
            close.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(170f, 100f), new Vector2(400f, 120f), new Vector2(0.5f, 0.5f));
        }

        private void Fill()
        {
            for (int i = _content.childCount - 1; i >= 0; i--)
            {
                Destroy(_content.GetChild(i).gameObject);
            }

            PlayerStatistics stats = App.Services.Statistics.Current;
            float y = Section("stats.bot", stats.Bot, 0f);
            Section("stats.online", stats.Online, y - 40f);
        }

        private float Section(string headingKey, ModeStatistics stats, float y)
        {
            TextMeshProUGUI header = Ui.Text(headingKey, _content, Loc.T(headingKey), 40f, Palette.Teal, TextAlignmentOptions.Left, bold: true);
            header.characterSpacing = 6f;
            header.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, y), new Vector2(780f, 60f), new Vector2(0f, 1f));
            y -= 70f;

            string[,] rows =
            {
                { "stats.games", stats.Games.ToString() },
                { "stats.wins", stats.Wins.ToString() },
                { "stats.losses", stats.Losses.ToString() },
                { "stats.winRate", stats.Games == 0 ? "-" : Mathf.RoundToInt(stats.WinRate * 100f) + "%" },
                { "stats.accuracy", stats.ShotsFired == 0 ? "-" : Mathf.RoundToInt(stats.Accuracy * 100f) + "%" }
            };

            for (int i = 0; i < rows.GetLength(0); i++)
            {
                TextMeshProUGUI name = Ui.Text("Name", _content, Loc.T(rows[i, 0]), 38f, Palette.TextDim, TextAlignmentOptions.Left);
                name.rectTransform.Place(new Vector2(0f, 1f), new Vector2(20f, y), new Vector2(500f, 56f), new Vector2(0f, 1f));
                TextMeshProUGUI value = Ui.Text("Value", _content, rows[i, 1], 40f, Palette.Sand, TextAlignmentOptions.Right, bold: true);
                value.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-20f, y), new Vector2(300f, 56f), new Vector2(1f, 1f));
                y -= 62f;
            }

            return y;
        }

        private void OnReset()
        {
            if (!_confirmReset)
            {
                _confirmReset = true;
                _reset.SetLabel(Loc.T("stats.sure"));
                return;
            }

            _confirmReset = false;
            _reset.SetLabel(Loc.T("stats.reset"));
            App.Services.Statistics.Reset();
            Fill();
        }
    }
}
