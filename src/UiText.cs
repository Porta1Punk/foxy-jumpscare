using System;
using System.Globalization;

namespace Foxy
{
    internal enum LanguageMode { Auto, Russian, English }

    internal sealed class UiText
    {
        private static readonly UiText Russian = new UiText(true);
        private static readonly UiText English = new UiText(false);
        private readonly bool ru;
        private readonly CultureInfo culture;

        private UiText(bool russian)
        {
            ru = russian;
            culture = CultureInfo.GetCultureInfo(ru ? "ru-RU" : "en-US");
        }

        public static UiText For(LanguageMode mode, CultureInfo displayLanguage) =>
            mode == LanguageMode.Russian ||
            (mode == LanguageMode.Auto && displayLanguage.TwoLetterISOLanguageName == "ru")
                ? Russian : English;

        public string Language => ru ? "Язык" : "Language";
        public string Auto => ru ? "Авто" : "Auto";
        public string AutoHint => ru ? "По языку интерфейса Windows" : "Use the Windows display language";
        public string On => ru ? "Скример включён" : "Jumpscares on";
        public string Off => ru ? "Скример выключен" : "Jumpscares off";
        public string Enable => ru ? "Включить скример" : "Enable jumpscares";
        public string Disable => ru ? "Выключить скример" : "Disable jumpscares";
        public string Settings => ru ? "Настройки…" : "Settings…";
        public string Exit => ru ? "Выход" : "Exit";
        public string Volume => ru ? "Громкость" : "Volume";
        public string Chance => ru ? "Шанс в секунду" : "Chance per second";
        public string OneIn => ru ? "1 из" : "1 in";
        public string Start => ru ? "Запускать при входе в Windows" : "Start when I sign in to Windows";
        public string Preview => ru ? "Проверить" : "Preview";
        public string PreviewHint => ru ? "Показать скример с выбранной громкостью" : "Play a jumpscare at the selected volume";
        public string Minimize => ru ? "Свернуть в трей" : "Minimize to tray";
        public string InvalidOdds => ru ? "Введите целое число от 1 до 2 147 483 647" : "Enter a whole number from 1 to 2,147,483,647";
        public string StartupReadError => ru ? "Не удалось прочитать параметры автозапуска Windows."
            : "Could not read Windows startup settings.";
        public string StartupWriteError => ru ? "Не удалось изменить автозапуск. Проверьте права доступа и длину пути к EXE."
            : "Could not change startup settings. Check your permissions and the length of the EXE path.";
        public string Welcome => ru ? "Приложение в трее. Чтобы открыть настройки, нажмите на лису рядом с часами или в меню скрытых значков."
            : "Foxy is in the system tray. Click the fox next to the clock or under hidden icons to open settings.";
        public string AudioError => ru ? "Не удалось воспроизвести звук. Проверьте устройство вывода."
            : "Could not play audio. Check your output device.";
        public string SaveError => ru ? "Не удалось сохранить настройки в папке приложения."
            : "Could not save settings in the app folder.";

        public string Number(int n) => n.ToString("N0", culture);

        public string Estimate(int seconds)
        {
            if (seconds == 1) return ru ? "Скример появится каждую секунду" : "A jumpscare will play every second";
            var t = TimeSpan.FromSeconds(seconds);
            string d = ru ? "дн." : "d", h = ru ? "ч." : "h", m = ru ? "мин." : "min", s = ru ? "с" : "s";
            string duration;
            if (t.Days >= 2) duration = $"{Number(t.Days)} {d}" + (t.Hours > 0 ? $" {t.Hours} {h}" : "");
            else if (t.TotalHours >= 1) duration = $"{(int)t.TotalHours} {h}" + (t.Minutes > 0 ? $" {t.Minutes} {m}" : "");
            else if (t.Minutes > 0) duration = $"{t.Minutes} {m}" + (t.Seconds > 0 ? $" {t.Seconds} {s}" : "");
            else duration = $"{seconds} {s}";
            return (ru ? "В среднем раз в " : "On average, once every ") + duration;
        }
    }
}
