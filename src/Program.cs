using System;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Foxy
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            bool automatic = Array.IndexOf(args, "--startup") >= 0;
            using var open = new EventWaitHandle(false, EventResetMode.AutoReset,
                @"Local\FoxyJumpscare.Open.65C2F5CD", out bool firstInstance);
            if (!firstInstance)
            {
                if (!automatic) open.Set();
                return;
            }

            Forms.Application.EnableVisualStyles();
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var controller = new TrayController(Options.FileName, automatic);
            var listener = ThreadPool.RegisterWaitForSingleObject(open, (_, __) =>
                app.Dispatcher.BeginInvoke(new Action(controller.OpenSettings)), null, Timeout.Infinite, false);
            app.Exit += (_, __) => listener.Unregister(null);
            app.Run();
        }
    }

    internal sealed class TrayController : IDisposable
    {
        private readonly string path;
        private readonly Options options;
        private readonly Forms.NotifyIcon tray = new Forms.NotifyIcon();
        private readonly Forms.MenuItem toggle = new Forms.MenuItem();
        private readonly Icon active = LoadIcon("fox.ico"), inactive = LoadIcon("off.ico");
        private readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private readonly DispatcherTimer save = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        private readonly RandomNumberGenerator rng = RandomNumberGenerator.Create();
        private SettingsWindow settings;
        private Playback player;
        private bool disposed;

        private static Icon LoadIcon(string name)
        {
            using var stream = Clip.Resource(name);
            return new Icon(stream, Forms.SystemInformation.SmallIconSize);
        }

        public TrayController(string path, bool automatic = false, Action<string> welcome = null)
        {
            this.path = path;
            options = Options.Load(path);
            toggle.Click += (_, __) => Toggle();
            tray.ContextMenu = new Forms.ContextMenu(new[] {
                toggle,
                new Forms.MenuItem("", (_, __) => OpenSettings()) { DefaultItem = true },
                new Forms.MenuItem("-"),
                new Forms.MenuItem("", (_, __) => Quit())
            });
            tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) OpenSettings(); };
            tray.BalloonTipClicked += (_, __) => OpenSettings();
            save.Tick += (_, __) => SaveNow();
            timer.Tick += (_, __) => Tick();
            RefreshState();
            tray.Visible = true;
            if (!automatic && !File.Exists(path))
            {
                welcome ??= Notify;
                welcome(options.Text.Welcome);
                SaveNow();
            }
        }

        private void Notify(string message) =>
            tray.ShowBalloonTip(4000, "Foxy Jumpscare", message, Forms.ToolTipIcon.None);

        internal void Toggle()
        {
            options.Enabled = !options.Enabled;
            Changed();
        }

        internal void Tick()
        {
            if (options.Enabled && settings?.Editing != true && player?.Playing != true &&
                Options.Roll(options.Odds, rng)) Play();
        }

        private void Play()
        {
            if (player == null)
            {
                player = new Playback();
                player.AudioFailed += () => Notify(options.Text.AudioError);
            }
            player.Play(options.Volume);
        }

        private void RefreshState()
        {
            var text = options.Text;
            toggle.Text = options.Enabled ? text.Disable : text.Enable;
            tray.ContextMenu.MenuItems[1].Text = text.Settings;
            tray.ContextMenu.MenuItems[3].Text = text.Exit;
            tray.Text = "Foxy Jumpscare • " + (options.Enabled ? text.On : text.Off);
            tray.Icon = options.Enabled ? active : inactive;
            settings?.RefreshState();
            if (options.Enabled) timer.Start();
            else
            {
                timer.Stop();
                player?.Stop();
            }
        }

        private void Changed()
        {
            RefreshState();
            save.Stop();
            save.Start();
        }

        private void SaveNow()
        {
            save.Stop();
            if (!options.Save(path)) Notify(options.Text.SaveError);
        }

        public void OpenSettings()
        {
            if (disposed) return;
            if (settings == null) settings = new SettingsWindow(options, Changed, Play);
            settings.Show();
            settings.Activate();
        }

        internal void Quit()
        {
            Dispose();
            Application.Current.Shutdown();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (settings != null)
            {
                settings.Exiting = true;
                settings.Close();
            }
            timer.Stop();
            if (save.IsEnabled) SaveNow();
            player?.Dispose();
            tray.Visible = false;
            tray.ContextMenu.Dispose();
            tray.Dispose();
            active.Dispose();
            inactive.Dispose();
            rng.Dispose();
        }
    }
}
