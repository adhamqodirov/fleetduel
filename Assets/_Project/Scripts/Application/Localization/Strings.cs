using System.Collections.Generic;

namespace FleetDuel.Application
{
    /// <summary>All user-facing text. Each entry is { English, Russian } (index = <see cref="Language"/>).</summary>
    public static class Strings
    {
        public static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            // ----- common -----
            ["common.done"] = new[] { "DONE", "ГОТОВО" },
            ["common.cancel"] = new[] { "CANCEL", "ОТМЕНА" },
            ["common.back"] = new[] { "BACK", "НАЗАД" },
            ["common.ok"] = new[] { "OK", "ОК" },
            ["common.you"] = new[] { "You", "Вы" },

            // ----- menu -----
            ["menu.title"] = new[] { "SEA BATTLE", "МОРСКОЙ БОЙ" },
            ["menu.subtitle"] = new[] { "NAVAL TACTICS", "МОРСКАЯ ТАКТИКА" },
            ["menu.playBot"] = new[] { "PLAY VS BOT", "ИГРАТЬ С БОТОМ" },
            ["menu.playOnline"] = new[] { "PLAY ONLINE", "ИГРАТЬ ОНЛАЙН" },
            ["menu.statistics"] = new[] { "STATISTICS", "СТАТИСТИКА" },
            ["menu.settings"] = new[] { "SETTINGS", "НАСТРОЙКИ" },
            ["menu.difficulty"] = new[] { "Bot difficulty: {0}", "Сложность бота: {0}" },
            ["menu.resume"] = new[] { "RESUME ONLINE MATCH", "ВЕРНУТЬСЯ В МАТЧ" },

            // ----- settings -----
            ["settings.title"] = new[] { "SETTINGS", "НАСТРОЙКИ" },
            ["settings.sound"] = new[] { "Sound effects", "Звуки" },
            ["settings.vibration"] = new[] { "Vibration", "Вибрация" },
            ["settings.botDifficulty"] = new[] { "Bot difficulty", "Сложность бота" },
            ["settings.language"] = new[] { "Language", "Язык" },
            ["settings.name"] = new[] { "Player name", "Имя игрока" },
            ["name.prefix"] = new[] { "Captain", "Капитан" },
            ["difficulty.easy"] = new[] { "Easy", "Лёгкий" },
            ["difficulty.normal"] = new[] { "Normal", "Обычный" },
            ["difficulty.easy.caps"] = new[] { "EASY", "ЛЁГКИЙ" },
            ["difficulty.normal.caps"] = new[] { "NORMAL", "ОБЫЧНЫЙ" },

            // ----- statistics -----
            ["stats.title"] = new[] { "STATISTICS", "СТАТИСТИКА" },
            ["stats.bot"] = new[] { "VS BOT", "С БОТОМ" },
            ["stats.online"] = new[] { "ONLINE", "ОНЛАЙН" },
            ["stats.games"] = new[] { "Games", "Игры" },
            ["stats.wins"] = new[] { "Wins", "Победы" },
            ["stats.losses"] = new[] { "Losses", "Поражения" },
            ["stats.winRate"] = new[] { "Win rate", "Процент побед" },
            ["stats.accuracy"] = new[] { "Accuracy", "Точность" },
            ["stats.reset"] = new[] { "RESET", "СБРОС" },
            ["stats.sure"] = new[] { "SURE?", "ТОЧНО?" },

            // ----- placement -----
            ["place.auto"] = new[] { "AUTO", "АВТО" },
            ["place.clear"] = new[] { "CLEAR", "ОЧИСТИТЬ" },
            ["place.ready"] = new[] { "READY", "ГОТОВО" },
            ["place.title"] = new[] { "Place your fleet", "Расставьте корабли" },
            ["place.hint"] = new[] { "Drag ships onto the grid. Tap a ship to rotate it.", "Перетащите корабли на поле. Нажмите на корабль, чтобы повернуть." },
            ["place.status"] = new[] { "Ships placed {0} / {1}", "Расставлено {0} из {1}" },
            ["place.complete"] = new[] { "Fleet ready - press READY", "Флот готов — нажмите «Готово»" },
            ["place.dragHint"] = new[] { "Drag the ship onto the grid", "Перетащите корабль на поле" },
            ["place.invalid"] = new[] { "That layout is not valid", "Так расставить нельзя" },
            ["place.waiting"] = new[] { "Waiting for the opponent...", "Ждём соперника..." },

            // ----- battle -----
            ["battle.yourTurn"] = new[] { "YOUR TURN", "ВАШ ХОД" },
            ["battle.enemyTurn"] = new[] { "ENEMY TURN", "ХОД СОПЕРНИКА" },
            ["battle.over"] = new[] { "BATTLE OVER", "БОЙ ОКОНЧЕН" },
            ["battle.hintYours"] = new[] { "Tap a cell in enemy waters to fire", "Нажмите на клетку вражеского поля" },
            ["battle.hintEnemy"] = new[] { "{0} is aiming...", "{0} целится..." },
            ["battle.yourFleet"] = new[] { "YOUR FLEET", "ВАШ ФЛОТ" },
            ["battle.shots"] = new[] { "Shots", "Выстрелы" },
            ["battle.hits"] = new[] { "Hits", "Попадания" },
            ["battle.accuracy"] = new[] { "Accuracy", "Точность" },
            ["battle.enemyShips"] = new[] { "Enemy ships", "Корабли врага" },
            ["battle.yourShips"] = new[] { "Your ships", "Ваши корабли" },
            ["battle.miss"] = new[] { "Miss", "Мимо" },
            ["battle.hit"] = new[] { "Hit!", "Попадание!" },
            ["battle.sunkEnemy"] = new[] { "You sunk the {0}!", "Потоплен: {0}!" },
            ["battle.sunkYours"] = new[] { "Your {0} was sunk!", "Ваш корабль потоплен: {0}" },
            ["battle.vs"] = new[] { "{0}  vs  {1}", "{0}  против  {1}" },
            ["battle.bot"] = new[] { "Bot (Normal)", "Бот (умный)" },
            ["battle.botEasy"] = new[] { "Bot (Easy)", "Бот (лёгкий)" },
            ["battle.opponent"] = new[] { "Opponent", "Соперник" },
            ["battle.reconnecting"] = new[] { "Reconnecting...", "Переподключение..." },
            ["battle.timer"] = new[] { "{0} s", "{0} с" },

            // ----- ships -----
            ["ship.carrier"] = new[] { "Carrier", "Авианосец" },
            ["ship.battleship"] = new[] { "Battleship", "Линкор" },
            ["ship.cruiser"] = new[] { "Cruiser", "Крейсер" },
            ["ship.submarine"] = new[] { "Submarine", "Подлодка" },
            ["ship.destroyer"] = new[] { "Destroyer", "Эсминец" },

            // ----- pause -----
            ["pause.title"] = new[] { "PAUSED", "ПАУЗА" },
            ["pause.resume"] = new[] { "RESUME", "ПРОДОЛЖИТЬ" },
            ["pause.surrender"] = new[] { "SURRENDER", "СДАТЬСЯ" },
            ["pause.confirmOnline"] = new[] { "Leave the match? You will lose.", "Покинуть матч? Вам засчитают поражение." },

            // ----- result -----
            ["result.victory"] = new[] { "VICTORY", "ПОБЕДА" },
            ["result.defeat"] = new[] { "DEFEAT", "ПОРАЖЕНИЕ" },
            ["result.wonDestroyed"] = new[] { "The enemy fleet is at the bottom of the sea", "Вражеский флот на дне" },
            ["result.lostDestroyed"] = new[] { "Your fleet was destroyed", "Ваш флот уничтожен" },
            ["result.wonForfeit"] = new[] { "Your opponent surrendered", "Соперник сдался" },
            ["result.lostForfeit"] = new[] { "You surrendered", "Вы сдались" },
            ["result.wonTimeout"] = new[] { "Your opponent ran out of time", "У соперника вышло время" },
            ["result.lostTimeout"] = new[] { "You ran out of time", "У вас вышло время" },
            ["result.accuracy"] = new[] { "Accuracy", "Точность" },
            ["result.shots"] = new[] { "Shots fired", "Выстрелов" },
            ["result.hits"] = new[] { "Hits", "Попаданий" },
            ["result.sunk"] = new[] { "Enemy ships sunk", "Потоплено кораблей" },
            ["result.duration"] = new[] { "Duration", "Длительность" },
            ["result.rematch"] = new[] { "REMATCH", "РЕВАНШ" },
            ["result.menu"] = new[] { "MAIN MENU", "В МЕНЮ" },

            // ----- online -----
            ["online.title"] = new[] { "PLAY ONLINE", "ИГРА ОНЛАЙН" },
            ["online.quick"] = new[] { "QUICK MATCH", "БЫСТРАЯ ИГРА" },
            ["online.friend"] = new[] { "PLAY WITH A FRIEND", "ИГРА С ДРУГОМ" },
            ["online.create"] = new[] { "CREATE ROOM", "СОЗДАТЬ КОМНАТУ" },
            ["online.join"] = new[] { "JOIN BY CODE", "ВОЙТИ ПО КОДУ" },
            ["online.enterCode"] = new[] { "Enter room code", "Введите код комнаты" },
            ["online.codeLabel"] = new[] { "Room code", "Код комнаты" },
            ["online.shareCode"] = new[] { "Tell this code to your friend", "Назовите этот код другу" },
            ["online.connecting"] = new[] { "Connecting...", "Подключение..." },
            ["online.searching"] = new[] { "Searching for an opponent", "Ищем соперника" },
            ["online.waitingFriend"] = new[] { "Waiting for your friend", "Ждём друга" },
            ["online.found"] = new[] { "Opponent found!", "Соперник найден!" },
            ["online.join.go"] = new[] { "JOIN", "ВОЙТИ" },
            ["online.err.unavailable"] = new[] { "Online play is unavailable right now. Check your connection and try again.", "Онлайн сейчас недоступен. Проверьте интернет и попробуйте снова." },
            ["online.err.codeInvalid"] = new[] { "Room not found. Check the code.", "Комната не найдена. Проверьте код." },
            ["online.err.codeFull"] = new[] { "That room is already full.", "В этой комнате уже играют." },
            ["online.err.generic"] = new[] { "Something went wrong. Please try again.", "Что-то пошло не так. Попробуйте ещё раз." },
            ["online.err.matchGone"] = new[] { "The match is no longer available.", "Матч больше недоступен." },
            ["online.err.notYourTurn"] = new[] { "Not your turn", "Сейчас не ваш ход" },
            ["online.opponentLeft"] = new[] { "Opponent left the match", "Соперник вышел из матча" },
            ["online.opponent"] = new[] { "Opponent", "Соперник" },
            ["online.codeHint"] = new[] { "CODE", "КОД" },
            ["online.roomClosed"] = new[] { "The room was closed.", "Комната закрыта." },
            ["online.reconnectFailed"] = new[] { "Could not rejoin the match.", "Не удалось вернуться в матч." }
        };
    }
}
