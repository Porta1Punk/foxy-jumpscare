using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Foxy
{
    internal partial class SettingsWindow : Window
    {
        private readonly Options options;
        private readonly Action changed;
        private readonly Action preview;
        private readonly Startup startup;
        private readonly Brush fieldBorder;
        private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
        internal bool Editing => IsVisible && Chance.IsKeyboardFocusWithin;
        internal bool Exiting;

        public SettingsWindow(Options options, Action changed, Action preview, Startup startup = null)
        {
            this.options = options;
            this.changed = changed;
            this.preview = preview;
            this.startup = startup ?? new Startup();
            InitializeComponent();
            Activated += (_, __) => RefreshStartup();
            RefreshStartup();
            fieldBorder = Field.BorderBrush;
            Level.Value = options.Volume;
            Percent.Text = options.Volume + "%";
            RefreshState();
            FormatChance();
        }

        public void RefreshState() => Switch.IsChecked = options.Enabled;

        private void RefreshStartup()
        {
            bool? enabled = startup.Read();
            AutoStart.IsEnabled = enabled.HasValue;
            AutoStart.IsChecked = enabled == true;
            StartupError.Text = "Не удалось прочитать параметры автозапуска Windows.";
            StartupError.Visibility = enabled.HasValue ? Visibility.Collapsed : Visibility.Visible;
        }

        private void ToggleStartup(object sender, RoutedEventArgs e)
        {
            bool saved = startup.Set(AutoStart.IsChecked == true);
            RefreshStartup();
            if (!saved)
            {
                StartupError.Text = "Не удалось изменить автозапуск. Проверьте права доступа и длину пути к EXE.";
                StartupError.Visibility = Visibility.Visible;
            }
        }

        private void Toggle(object sender, RoutedEventArgs e)
        {
            options.Enabled = Switch.IsChecked == true;
            changed();
        }

        private void VolumeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            Percent.Text = (int)e.NewValue + "%";
            if (options.Volume == (int)e.NewValue) return;
            options.Volume = (int)e.NewValue;
            changed();
        }

        private static string Estimate(int seconds)
        {
            if (seconds == 1) return "Скример появится каждую секунду";
            var t = TimeSpan.FromSeconds(seconds);
            string duration;
            if (t.Days >= 2) duration = t.Days.ToString("N0", Russian) + " дн." + (t.Hours > 0 ? $" {t.Hours} ч." : "");
            else if (t.TotalHours >= 1) duration = $"{(int)t.TotalHours} ч." + (t.Minutes > 0 ? $" {t.Minutes} мин." : "");
            else if (t.Minutes > 0) duration = $"{t.Minutes} мин." + (t.Seconds > 0 ? $" {t.Seconds} с" : "");
            else duration = $"{seconds} с";
            return "В среднем раз в " + duration;
        }

        private void FormatChance()
        {
            Chance.Text = options.Odds.ToString("N0", Russian);
            Field.BorderBrush = fieldBorder;
        }

        private void BeginEdit(object sender, KeyboardFocusChangedEventArgs e)
        {
            Chance.Text = options.Odds.ToString();
            Chance.SelectAll();
            Field.BorderBrush = (Brush)Resources["Accent"];
        }

        private void OddsChanged(object sender, TextChangedEventArgs e)
        {
            bool valid = Options.ParseOdds(Chance.Text, out int n);
            Average.Text = valid ? Estimate(n) : "Введите целое число от 1 до 2 147 483 647";
            Average.Foreground = (Brush)Resources[valid ? "Muted" : "Accent"];
        }

        private void EndEdit(object sender, KeyboardFocusChangedEventArgs e) => Commit();

        private void Commit()
        {
            if (Options.ParseOdds(Chance.Text, out int n) && options.Odds != n)
            {
                options.Odds = n;
                changed();
            }
            FormatChance();
        }

        private void Preview(object sender, RoutedEventArgs e) => preview();

        private void OnKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && Editing)
            {
                if (Options.ParseOdds(Chance.Text, out _)) Switch.Focus();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                if (Editing) { FormatChance(); Switch.Focus(); }
                else HideSettings(sender, e);
                e.Handled = true;
            }
        }

        private void HideSettings(object sender, RoutedEventArgs e)
        {
            Commit();
            Switch.Focus();
            Hide();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!Exiting)
            {
                e.Cancel = true;
                HideSettings(this, null);
            }
            base.OnClosing(e);
        }
    }
}
