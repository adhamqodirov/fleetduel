using FleetDuel.Application;
using FleetDuel.Core.Bot;
using FleetDuel.Presentation.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleetDuel.Presentation.Screens
{
    public sealed class MenuScreen : ScreenBase
    {
        private TextMeshProUGUI _difficulty;

        public void Build()
        {
            RectTransform logo = Ui.Rect("Logo", Root);
            logo.Place(new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(900f, 560f), new Vector2(0.5f, 1f));
            BuildEmblem(logo);

            TextMeshProUGUI title = Ui.Text("Title", logo, "", 118f, Palette.Sand, TextAlignmentOptions.Center, bold: true).Localize("menu.title");
            title.characterSpacing = 4f;
            title.enableAutoSizing = true;
            title.fontSizeMax = 118f;
            title.fontSizeMin = 60f;
            title.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(900f, 150f), new Vector2(0.5f, 0.5f));

            TextMeshProUGUI subtitle = Ui.Text("Subtitle", logo, "", 38f, Palette.Teal, TextAlignmentOptions.Center, bold: true).Localize("menu.subtitle");
            subtitle.characterSpacing = 10f;
            subtitle.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(900f, 60f), new Vector2(0.5f, 0.5f));

            // Gentle bob so the menu feels alive.
            Vector2 logoBase = logo.anchoredPosition;
            TweenRunner.Run(1e6f, t => logo.anchoredPosition = logoBase + new Vector2(0f, Mathf.Sin(Time.time * 1.4f) * 8f), Ease.Linear, null, logo);

            RectTransform buttons = Ui.Rect("Buttons", Root);
            buttons.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(780f, 760f), new Vector2(0.5f, 0.5f));
            var layout = buttons.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 34f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            Ui.Button("PlayBot", buttons, "", ButtonStyle.Primary, new Vector2(760f, 160f), App.StartBotMatch, 54f).Localize("menu.playBot");

            _difficulty = Ui.Text("Difficulty", buttons, string.Empty, 32f, Palette.TextDim, TextAlignmentOptions.Center);
            _difficulty.rectTransform.sizeDelta = new Vector2(760f, 30f);
            RefreshDifficulty();

            Ui.Button("PlayOnline", buttons, "", ButtonStyle.Secondary, new Vector2(760f, 140f), OnPlayOnline).Localize("menu.playOnline");
            Ui.Button("Statistics", buttons, "", ButtonStyle.Ghost, new Vector2(760f, 120f),
                () => App.OpenPopup<StatisticsPopup>(new Vector2(900f, 1180f), p => p.Build())).Localize("menu.statistics");
            Ui.Button("Settings", buttons, "", ButtonStyle.Ghost, new Vector2(760f, 120f),
                () => App.OpenPopup<SettingsPopup>(new Vector2(900f, 1120f), p => p.Build(RefreshDifficulty))).Localize("menu.settings");

            BuildLanguageButton();

            // Stagger the buttons in.
            for (int i = 0; i < buttons.childCount; i++)
            {
                Transform child = buttons.GetChild(i);
                child.localScale = Vector3.one * 0.6f;
                child.TweenScale(1f, 0.4f, Ease.OutBack, null, 0.08f + i * 0.06f);
            }

            TextMeshProUGUI version = Ui.Text("Version", Root, "v" + UnityEngine.Application.version, 26f, Palette.TextDim.WithAlpha(0.6f));
            version.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(400f, 40f));
        }

        private static void BuildEmblem(RectTransform logo)
        {
            RectTransform emblem = Ui.Rect("Emblem", logo);
            emblem.Place(new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(300f, 300f), new Vector2(0.5f, 1f));

            Image glow = Ui.Image("Glow", emblem, Sprites.SoftCircle, Palette.Teal.WithAlpha(0.25f));
            glow.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 460f));
            Image disc = Ui.Image("Disc", emblem, Sprites.Circle, Palette.Panel);
            disc.rectTransform.Stretch();
            Image ring = Ui.Image("Ring", emblem, Sprites.Ring, Palette.Teal);
            ring.rectTransform.Stretch();

            // Crosshair.
            for (int i = 0; i < 2; i++)
            {
                Image line = Ui.Image("Line", emblem, Sprites.White, Palette.Teal.WithAlpha(0.5f));
                line.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, i == 0 ? new Vector2(250f, 4f) : new Vector2(4f, 250f));
            }

            // Little ship silhouette.
            Image hull = Ui.Image("Hull", emblem, Sprites.Circle, Palette.ShipHull).MakePill(54f);
            hull.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(190f, 54f));
            Image tower = Ui.Panel("Tower", emblem, Palette.ShipHull, 10f);
            tower.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-10f, 8f), new Vector2(60f, 40f));
            Image deck = Ui.Image("Deck", emblem, Sprites.Circle, Palette.ShipDeck).MakePill(14f);
            deck.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(130f, 14f));

            // Hit marker.
            Image hitGlow = Ui.Image("HitGlow", emblem, Sprites.SoftCircle, Palette.Fire.WithAlpha(0.8f));
            hitGlow.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(70f, 70f), new Vector2(110f, 110f));
            hitGlow.gameObject.AddComponent<Board.Flicker>();
            Image cross = Ui.Image("Cross", emblem, Sprites.Cross, Palette.Hit);
            cross.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(70f, 70f), new Vector2(70f, 70f));

            // Slow rotating ring.
            TweenRunner.Run(1e6f, t => ring.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Time.time * 12f), Ease.Linear, null, ring);
        }

        private void RefreshDifficulty()
        {
            BotDifficulty difficulty = App.Services.Settings.Current.BotDifficulty;
            string name = Loc.T(difficulty == BotDifficulty.Easy ? "difficulty.easy" : "difficulty.normal");
            _difficulty.text = Loc.F("menu.difficulty", name);
        }

        private void OnPlayOnline()
        {
            App.OpenOnline();
        }

        private void BuildLanguageButton()
        {
            Button button = Ui.Button("Language", Root, string.Empty, ButtonStyle.Ghost, new Vector2(190f, 96f), App.ToggleLanguage, 40f);
            button.GetComponent<RectTransform>().Place(new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(190f, 96f), new Vector2(1f, 1f));
            button.GetComponentInChildren<TextMeshProUGUI>().Localize(LanguageLabel);
        }

        internal static string LanguageLabel()
        {
            return Loc.Current == Language.Russian
                ? "<color=#2EC4B6>RU</color> | EN"
                : "RU | <color=#2EC4B6>EN</color>";
        }

        protected override void OnLanguageChanged() => RefreshDifficulty();

        public override void OnBack()
        {
            UnityEngine.Application.Quit();
        }
    }
}
