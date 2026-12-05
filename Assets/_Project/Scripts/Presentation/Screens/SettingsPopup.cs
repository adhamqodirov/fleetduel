using System;
using FleetDuel.Application;
using FleetDuel.Core.Bot;
using FleetDuel.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleetDuel.Presentation.Screens
{
    public sealed class SettingsPopup : PopupBase
    {
        private Action _changed;
        private Button _easy;
        private Button _normal;

        public void Build(Action changed)
        {
            _changed = changed;
            GameSettings settings = App.Services.Settings.Current;

            TextMeshProUGUI title = Ui.Text("Title", Panel, "SETTINGS", 64f, Palette.Sand, TextAlignmentOptions.Center, bold: true);
            title.characterSpacing = 6f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(800f, 90f), new Vector2(0.5f, 0.5f));

            Row("Sound effects", -240f, settings.SoundEnabled, value =>
            {
                settings.SoundEnabled = value;
                Save();
            });
            Row("Vibration", -380f, settings.VibrationEnabled, value =>
            {
                settings.VibrationEnabled = value;
                Save();
                if (value)
                {
                    App.Services.Haptics.Play(Infrastructure.HapticStrength.Medium);
                }
            });

            TextMeshProUGUI label = Ui.Text("BotLabel", Panel, "Bot difficulty", 44f, Palette.Sand, TextAlignmentOptions.Left);
            label.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -510f), new Vector2(740f, 70f), new Vector2(0.5f, 0.5f));

            RectTransform segment = Ui.Rect("Difficulty", Panel);
            segment.Place(new Vector2(0.5f, 1f), new Vector2(0f, -620f), new Vector2(740f, 110f), new Vector2(0.5f, 0.5f));
            _easy = Ui.Button("Easy", segment, "EASY", ButtonStyle.Ghost, new Vector2(360f, 110f), () => SetDifficulty(BotDifficulty.Easy), 40f);
            _easy.GetComponent<RectTransform>().Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(360f, 110f), new Vector2(0f, 0.5f));
            _normal = Ui.Button("Normal", segment, "NORMAL", ButtonStyle.Ghost, new Vector2(360f, 110f), () => SetDifficulty(BotDifficulty.Normal), 40f);
            _normal.GetComponent<RectTransform>().Place(new Vector2(1f, 0.5f), Vector2.zero, new Vector2(360f, 110f), new Vector2(1f, 0.5f));
            HighlightDifficulty();

            Button close = Ui.Button("Close", Panel, "DONE", ButtonStyle.Primary, new Vector2(500f, 130f), Close);
            close.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(500f, 130f), new Vector2(0.5f, 0.5f));
        }

        private void Row(string text, float y, bool value, Action<bool> changed)
        {
            TextMeshProUGUI label = Ui.Text(text, Panel, text, 44f, Palette.Sand, TextAlignmentOptions.Left);
            label.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(-80f, y), new Vector2(580f, 80f), new Vector2(0.5f, 0.5f));
            ToggleSwitch toggle = ToggleSwitch.Create(Panel, value, changed);
            ((RectTransform)toggle.transform).Place(new Vector2(0.5f, 1f), new Vector2(295f, y), new Vector2(150f, 80f), new Vector2(0.5f, 0.5f));
        }

        private void SetDifficulty(BotDifficulty difficulty)
        {
            App.Services.Settings.Current.BotDifficulty = difficulty;
            Save();
            HighlightDifficulty();
        }

        private void HighlightDifficulty()
        {
            bool easy = App.Services.Settings.Current.BotDifficulty == BotDifficulty.Easy;
            Paint(_easy, easy);
            Paint(_normal, !easy);
        }

        private static void Paint(Button button, bool selected)
        {
            ((Image)button.targetGraphic).color = selected ? Palette.Teal : Palette.PanelLight;
            button.GetComponentInChildren<TextMeshProUGUI>().color = selected ? Palette.TextDark : Palette.Sand;
        }

        private void Save()
        {
            App.Services.Settings.Save();
            _changed?.Invoke();
        }
    }
}
