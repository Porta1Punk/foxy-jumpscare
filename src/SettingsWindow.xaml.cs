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
        internal bool Editing => IsVisible && Chance.IsKeyboardFocusWithin;
        internal bool Exiting;

        public SettingsWindow(Options options, Action changed, Action preview, Startup startup = null)
        {
            this.options = options;
            this.changed = changed;
            this.preview = preview;
            this.startup = startup ?? new Startup();
            InitializeComponent();
            DataContext = options.Text;
            var selection = options.Language == LanguageMode.English ? English :
                            options.Language == LanguageMode.Russian ? Russian : Automatic;
            selection.IsChecked = true;
            Activated += (_, __) => RefreshStartup();
            RefreshStartup();
            fieldBorder = Field.BorderBrush;
            Level.Value = options.Volume;
            Percent.Text = options.Volume + "%";
            RefreshState();
            FormatChance();
        }

        public void RefreshState() => Switch.IsChecked = options.Enabled;

        private void LanguageChanged(object sender, RoutedEventArgs e)
        {
            var mode = sender == English ? LanguageMode.English :
                       sender == Russian ? LanguageMode.Russian : LanguageMode.Auto;
            if (mode == options.Language) return;
            options.Language = mode;
            DataContext = options.Text;
            RefreshStartup();
            FormatChance();
            changed();
        }

        private void RefreshStartup()
        {
            bool? enabled = startup.Read();
            AutoStart.IsEnabled = enabled.HasValue;
            AutoStart.IsChecked = enabled == true;
            StartupError.Text = options.Text.StartupReadError;
            StartupError.Visibility = enabled.HasValue ? Visibility.Collapsed : Visibility.Visible;
        }

        private void ToggleStartup(object sender, RoutedEventArgs e)
        {
            bool saved = startup.Set(AutoStart.IsChecked == true);
            RefreshStartup();
            if (!saved)
            {
                StartupError.Text = options.Text.StartupWriteError;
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

        private void FormatChance()
        {
            Chance.Text = options.Text.Number(options.Odds);
            UpdateEstimate();
            Field.BorderBrush = fieldBorder;
        }

        private void BeginEdit(object sender, KeyboardFocusChangedEventArgs e)
        {
            Chance.Text = options.Odds.ToString(CultureInfo.InvariantCulture);
            Chance.SelectAll();
            Field.BorderBrush = (Brush)Resources["Accent"];
        }

        private void OddsChanged(object sender, TextChangedEventArgs e) => UpdateEstimate();

        private void UpdateEstimate()
        {
            bool valid = Options.ParseOdds(Chance.Text, out int n);
            Average.Text = valid ? options.Text.Estimate(n) : options.Text.InvalidOdds;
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
