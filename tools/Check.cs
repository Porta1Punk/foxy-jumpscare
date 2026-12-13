using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Foxy
{
    internal static class Check
    {
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hwnd, out RectInt rect);
        private struct RectInt { public int Left, Top, Right, Bottom; }
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private static T Get<T>(object instance, string name) =>
            (T)instance.GetType().GetField(name, Fields).GetValue(instance);
        private static void Assert(bool condition, string scope)
        {
            if (!condition) throw new Exception(scope);
            Console.WriteLine("OK " + scope);
        }

        private static void Screenshot(SettingsWindow window, string name)
        {
            window.UpdateLayout();
            var root = (FrameworkElement)window.Content;
            var bitmap = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(root);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var file = File.Create(Path.Combine("build", name + ".png"));
            encoder.Save(file);
        }

        private static async Task Test()
        {
            var path = Path.GetFullPath("build/test.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Assert(new Options().Odds == 100000, "Default chance 1 in 100000");
            File.WriteAllLines(path, new[] { "740", "31", "True" });
            var old = Options.Load(path);
            Assert(old.Odds == 740 && old.Enabled && old.Volume == 31 && old.Language == LanguageMode.Auto,
                   "Upgrade from v1.0.0 keeps user preferences");
            foreach (string name in new[] { "ru-RU", "ru", "en-US", "ja-JP", "de-DE", "uk-UA" })
            {
                var culture = CultureInfo.GetCultureInfo(name);
                var text = UiText.For(LanguageMode.Auto, culture);
                Assert(text.Settings == (name.StartsWith("ru") ? "Настройки…" : "Settings…"), "Auto " + name);
            }
            Assert(Options.ParseOdds("2,147,483,647", out int max) && max == int.MaxValue &&
                   !Options.ParseOdds("12,5", out _), "English grouping and invalid decimals");
            var options = new Options { Odds = 1, Volume = 0 };
            Assert(options.Save(path) && Options.Load(path).Odds == 1, "Save and load");
            Assert(!Options.ParseOdds("0", out _) && !Options.ParseOdds("-1", out _) &&
                   !Options.ParseOdds("2147483648", out _) && Options.ParseOdds("1 000 000", out int n)
                   && n == 1000000, "Chance validation");
            var clip = new Clip();
            var muted = clip.AtVolume(0);
            var full = clip.AtVolume(100);
            var reduced = clip.AtVolume(20);
            int peak = 0;
            for (int i = 44; i < full.Length; i += 2)
            {
                short sample = BitConverter.ToInt16(full, i);
                peak = Math.Max(peak, Math.Abs((int)sample));
                if (BitConverter.ToInt16(muted, i) != 0 || BitConverter.ToInt16(reduced, i) != sample / 5)
                    throw new Exception("PCM scaling");
            }
            Assert(peak > 30000 && clip.Frames.Length == 26 && clip.Duration > 0.87 && clip.Duration < 0.90,
                   "26 frames, WAV and volume 0 / 20 / 100");
            string keyPath = @"Software\FoxyJumpscareTest-" + Guid.NewGuid().ToString("N");
            var startup = new Startup(keyPath);
            var uiOptions = new Options { Language = LanguageMode.Russian };
            var settings = new SettingsWindow(uiOptions, () => {}, () => {}, startup) {
                ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -30000, Top = -30000
            };
            settings.Show();
            await Task.Delay(150);
            Screenshot(settings, "settings");
            Assert((string)settings.Switch.Content == "Скример выключен", "Russian settings");
            settings.English.IsChecked = true;
            await Task.Delay(60);
            Screenshot(settings, "settings-en");
            Assert((string)settings.Switch.Content == "Jumpscares off" && settings.Chance.Text == "100,000" &&
                   settings.Average.Text.Contains("27 h 46 min") && uiOptions.Language == LanguageMode.English,
                   "Instant English switch and localized time");
            string languagePath = path + ".lang";
            Assert(uiOptions.Save(languagePath) && Options.Load(languagePath).Language == LanguageMode.English,
                   "Manual language survives restart");
            File.Delete(languagePath);
            settings.Automatic.IsChecked = true;
            Assert(uiOptions.Language == LanguageMode.Auto && settings.DataContext == uiOptions.Text,
                   "Restore automatic mode");
            settings.Russian.IsChecked = true;
            await Task.Delay(50);
            Assert((string)settings.Switch.Content == "Скример выключен" && settings.Average.Text.Contains("мин."),
                   "Switch back without restart");
            try
            {
                Assert(settings.AutoStart.IsChecked == false, "Startup disabled by default");
                settings.AutoStart.IsChecked = true;
                settings.AutoStart.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                using var key = Registry.CurrentUser.OpenSubKey(keyPath);
                string expected = "\"" + Assembly.GetExecutingAssembly().Location + "\" --startup";
                Assert(startup.Read() == true && (string)key.GetValue("FoxyJumpscare") == expected,
                       "Startup switch registers quoted EXE with automatic mode");
                settings.AutoStart.IsChecked = false;
                settings.AutoStart.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                Assert(startup.Read() == false && key.GetValue("FoxyJumpscare") == null, "Startup switch removes entry");
            }
            finally { Registry.CurrentUser.DeleteSubKey(keyPath, false); }
            settings.Switch.IsChecked = true;
            settings.Level.Value = 100;
            settings.Chance.Text = "2 147 483 647";
            await Task.Delay(40);
            Screenshot(settings, "settings-on");
            settings.Close();
            Assert(!settings.IsVisible, "Close to tray");
            settings.Exiting = true;
            settings.Close();

            string fresh = Path.GetFullPath("build/first-" + Guid.NewGuid().ToString("N") + ".txt");
            int notices = 0;
            Action<string> welcome = _ => notices++;
            using (var automatic = new TrayController(fresh, true, welcome))
                Assert(notices == 0 && !File.Exists(fresh), "Windows startup skips first-run notification");
            using (var manual = new TrayController(fresh, false, welcome))
                Assert(notices == 1 && File.Exists(fresh), "Welcome on first manual launch");
            using (var next = new TrayController(fresh, false, welcome))
                Assert(notices == 1, "No repeat notification");
            File.Delete(fresh);
            using var controller = new TrayController(path);
            var player = new Playback();
            var overlay = Get<Window>(player, "overlay");
            overlay.Opacity = 0;
            typeof(TrayController).GetField("player", Fields).SetValue(controller, player);
            var tray = Get<Forms.NotifyIcon>(controller, "tray");
            var timer = Get<DispatcherTimer>(controller, "timer");
            var actual = Get<Options>(controller, "options");
            actual.Language = LanguageMode.English;
            controller.Toggle();
            Assert(tray.ContextMenu.MenuItems[0].Text == "Disable jumpscares" &&
                   tray.ContextMenu.MenuItems[1].Text == "Settings…" && tray.Text.Contains("Jumpscares on"), "English tray");
            actual.Language = LanguageMode.Russian;
            controller.Toggle();
            Assert(tray.ContextMenu.MenuItems[0].Text == "Включить скример" &&
                   tray.ContextMenu.MenuItems[3].Text == "Выход", "Russian tray");
            Assert(tray.Visible && tray.Icon != null && !timer.IsEnabled, "Tray starts disabled");
            tray.ContextMenu.MenuItems[0].PerformClick();
            Assert(timer.IsEnabled && timer.Interval == TimeSpan.FromSeconds(1), "Enable and 1 s timer");
            await Task.Delay(1200);
            Assert(Options.Load(path).Enabled && player.Playing && overlay.IsVisible, "Guaranteed trigger");
            var handle = Get<IntPtr>(player, "handle");
            var bounds = Forms.Screen.FromPoint(Forms.Cursor.Position).Bounds;
            GetWindowRect(handle, out RectInt r);
            Console.WriteLine($"Overlay {r.Left},{r.Top} {r.Right},{r.Bottom} / {bounds}");
            Assert(r.Left == bounds.Left && r.Top == bounds.Top && r.Right == bounds.Right &&
                   r.Bottom == bounds.Bottom && (GetWindowLong(handle, -20) & 0x08000020) == 0x08000020,
                   "Screen bounds, no activation, click-through");
            timer.Stop();
            await Task.Delay(850);
            Assert(!player.Playing && !overlay.IsVisible, "Automatic hide");
            var wave = Get<byte[]>(Get<Clip>(player, "clip"), "wave");
            Array.Clear(wave, 44, wave.Length - 44);
            Get<Options>(controller, "options").Volume = 20;
            bool audioError = false;
            player.AudioFailed += () => audioError = true;
            controller.Tick();
            Assert(player.Playing, "Replay");
            Assert(!audioError && Get<GCHandle>(player, "audio").IsAllocated, "WinMM playback of silence");
            await Task.Delay(320);
            var frame = Get<ImageBrush>(player, "picture").ImageSource;
            Assert(Array.IndexOf(Get<Clip>(player, "clip").Frames, frame) > 0, "Frame advance");
            tray.ContextMenu.MenuItems[0].PerformClick();
            Assert(!timer.IsEnabled && !player.Playing, "Disable during playback");
            controller.Dispose();
            Assert(!Options.Load(path).Enabled, "Saved disabled state");
        }

        [STAThread]
        public static int Main()
        {
            Forms.Application.EnableVisualStyles();
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Startup += async (_, __) =>
            {
                try { await Test(); app.Shutdown(0); }
                catch (Exception ex) { Console.WriteLine(ex); app.Shutdown(1); }
            };
            return app.Run();
        }
    }
}
