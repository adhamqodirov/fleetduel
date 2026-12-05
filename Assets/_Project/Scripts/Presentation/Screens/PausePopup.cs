using System;
using FleetDuel.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleetDuel.Presentation.Screens
{
    public sealed class PausePopup : PopupBase
    {
        private Action _resume;
        private Action _surrender;

        public void Build(Action resume, Action surrender)
        {
            _resume = resume;
            _surrender = surrender;

            TextMeshProUGUI title = Ui.Text("Title", Panel, "PAUSED", 70f, Palette.Sand, TextAlignmentOptions.Center, bold: true);
            title.characterSpacing = 8f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(700f, 100f), new Vector2(0.5f, 0.5f));

            Button resumeButton = Ui.Button("Resume", Panel, "RESUME", ButtonStyle.Primary, new Vector2(600f, 140f), Close);
            resumeButton.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(600f, 140f), new Vector2(0.5f, 0.5f));

            Button surrenderButton = Ui.Button("Surrender", Panel, "SURRENDER", ButtonStyle.Danger, new Vector2(600f, 120f), () =>
            {
                _resume = null;
                Close();
                _surrender?.Invoke();
            });
            surrenderButton.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(600f, 120f), new Vector2(0.5f, 0.5f));
        }

        protected override void OnClosing() => _resume?.Invoke();
    }
}
