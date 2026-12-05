using System;
using FleetDuel.Application;
using FleetDuel.Infrastructure;
using FleetDuel.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleetDuel.Presentation.Screens
{
    /// <summary>Win/lose banner, accuracy, shots, duration; Rematch (bot) and Menu (GAME_DESIGN.md §4.3).</summary>
    public sealed class ResultScreen : ScreenBase
    {
        public void Build(IMatchSession session)
        {
            MatchView view = session.View;
            bool won = view.Result == MatchResult.Won;

            Image glow = Ui.Image("Glow", Root, Sprites.SoftCircle, (won ? Palette.Gold : Palette.Hit).WithAlpha(0.22f));
            glow.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(1100f, 1100f), new Vector2(0.5f, 0.5f));

            TextMeshProUGUI title = Ui.Text("Title", Root, won ? "VICTORY" : "DEFEAT", 150f, won ? Palette.Gold : Palette.Hit, TextAlignmentOptions.Center, bold: true);
            title.characterSpacing = 10f;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -380f), new Vector2(1000f, 200f), new Vector2(0.5f, 0.5f));
            title.rectTransform.localScale = Vector3.one * 0.3f;
            title.rectTransform.TweenScale(1f, 0.6f, Ease.OutBack, null, 0.1f);

            TextMeshProUGUI reason = Ui.Text("Reason", Root, Reason(view, won), 40f, Palette.Sand);
            reason.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -510f), new Vector2(1000f, 60f), new Vector2(0.5f, 0.5f));

            Image card = Ui.Panel("Card", Root, Palette.Panel.WithAlpha(0.92f), 40f);
            card.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -600f), new Vector2(880f, 520f), new Vector2(0.5f, 1f));

            int enemySunk = view.EnemyGrid.SunkShips.Count;
            int total = view.Rules.Fleet.Count;
            TimeSpan duration = view.Duration;
            Row(card.rectTransform, 0, "Accuracy", Mathf.RoundToInt(view.Accuracy * 100f), "{0}%");
            Row(card.rectTransform, 1, "Shots fired", view.ShotsFired, "{0}");
            Row(card.rectTransform, 2, "Hits", view.Hits, "{0}");
            Row(card.rectTransform, 3, "Enemy ships sunk", enemySunk, "{0} / " + total);
            StaticRow(card.rectTransform, 4, "Duration", $"{(int)duration.TotalMinutes}:{duration.Seconds:00}");

            RectTransform buttons = Ui.Rect("Buttons", Root);
            buttons.Place(new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(760f, 330f), new Vector2(0.5f, 0f));
            if (session is LocalMatchSession)
            {
                Button rematch = Ui.Button("Rematch", buttons, "REMATCH", ButtonStyle.Primary, new Vector2(760f, 150f), App.StartBotMatch, 52f);
                rematch.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), Vector2.zero, new Vector2(760f, 150f), new Vector2(0.5f, 1f));
            }

            Button menu = Ui.Button("Menu", buttons, "MAIN MENU", ButtonStyle.Secondary, new Vector2(760f, 130f), App.ShowMenu);
            menu.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), Vector2.zero, new Vector2(760f, 130f), new Vector2(0.5f, 0f));

            if (won)
            {
                App.Feedback(SoundId.Win, HapticStrength.Heavy);
                App.Effects.Confetti(70);
            }
            else
            {
                App.Feedback(SoundId.Lose, HapticStrength.Medium);
            }
        }

        private static string Reason(MatchView view, bool won)
        {
            switch (view.EndReason)
            {
                case MatchEndReason.Forfeit:
                    return won ? "Your opponent surrendered" : "You surrendered";
                case MatchEndReason.Timeout:
                    return won ? "Your opponent ran out of time" : "You ran out of time";
                default:
                    return won ? "The enemy fleet is at the bottom of the sea" : "Your fleet was destroyed";
            }
        }

        private static (TextMeshProUGUI name, TextMeshProUGUI value) Line(RectTransform card, int index, string name)
        {
            float y = -60f - index * 96f;
            TextMeshProUGUI label = Ui.Text("Name", card, name, 40f, Palette.TextDim, TextAlignmentOptions.Left);
            label.rectTransform.Place(new Vector2(0f, 1f), new Vector2(60f, y), new Vector2(500f, 70f), new Vector2(0f, 0.5f));
            TextMeshProUGUI value = Ui.Text("Value", card, string.Empty, 48f, Palette.Sand, TextAlignmentOptions.Right, bold: true);
            value.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-60f, y), new Vector2(320f, 70f), new Vector2(1f, 0.5f));
            return (label, value);
        }

        private static void Row(RectTransform card, int index, string name, int target, string format)
        {
            TextMeshProUGUI value = Line(card, index, name).value;
            value.text = string.Format(format, 0);
            // Count up for a bit of drama.
            TweenRunner.Run(0.8f, t => value.text = string.Format(format, Mathf.RoundToInt(target * t)), Ease.OutCubic, null, value, 0.3f + index * 0.1f);
        }

        private static void StaticRow(RectTransform card, int index, string name, string text)
        {
            Line(card, index, name).value.text = text;
        }

        public override void OnBack() => App.ShowMenu();
    }
}
