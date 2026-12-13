using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Foxy
{
    internal sealed class Clip
    {
        public readonly BitmapSource[] Frames;
        public readonly double FrameRate;
        public readonly double Duration;
        private readonly byte[] wave;

        internal static Stream Resource(string name) =>
            Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            ?? throw new InvalidDataException(name);

        public Clip()
        {
            using var input = new BinaryReader(new GZipStream(Resource("clip.gz"), CompressionMode.Decompress));
            int width = input.ReadInt32(), height = input.ReadInt32();
            Frames = new BitmapSource[input.ReadInt32()];
            FrameRate = (double)input.ReadInt32() / input.ReadInt32();
            for (int i = 0; i < Frames.Length; i++)
            {
                var pixels = input.ReadBytes(width * height * 4);
                Frames[i] = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, pixels, width * 4);
                Frames[i].Freeze();
            }
            using var sound = new MemoryStream();
            input.BaseStream.CopyTo(sound);
            wave = sound.ToArray();
            Duration = Math.Max(Frames.Length / FrameRate, (wave.Length - 44) / (44100.0 * 4));
        }

        public byte[] AtVolume(int volume)
        {
            // prepare.py always writes canonical 16-bit stereo PCM with a 44-byte WAV header.
            var result = (byte[])wave.Clone();
            for (int i = 44; i < wave.Length; i += 2)
            {
                int sample = BitConverter.ToInt16(wave, i) * volume / 100;
                result[i] = (byte)sample;
                result[i + 1] = (byte)(sample >> 8);
            }
            return result;
        }
    }

    internal sealed class Playback : IDisposable
    {
        [DllImport("winmm.dll", EntryPoint = "PlaySoundW", ExactSpelling = true)]
        private static extern bool PlaySound(IntPtr sound, IntPtr module, uint flags);
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int style);
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);

        private readonly Clip clip = new Clip();
        private readonly Stopwatch clock = new Stopwatch();
        private readonly DispatcherTimer end = new DispatcherTimer();
        private readonly ImageBrush picture = new ImageBrush {
            Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Top
        };
        private readonly Window overlay;
        private readonly IntPtr handle;
        private GCHandle audio;
        public bool Playing => clock.IsRunning;
        public event Action AudioFailed;

        public Playback()
        {
            // Rendering can pause when Windows locks or the display turns off.
            end.Interval = TimeSpan.FromSeconds(clip.Duration);
            end.Tick += (_, __) => Stop();
            overlay = new Window {
                WindowStyle = WindowStyle.None, AllowsTransparency = true,
                ShowInTaskbar = false, ShowActivated = false, Focusable = false,
                ResizeMode = ResizeMode.NoResize, Topmost = true,
                IsHitTestVisible = false, Background = picture, Width = 1, Height = 1
            };
            handle = new WindowInteropHelper(overlay).EnsureHandle();
            const int exStyle = -20, transparent = 0x20, toolWindow = 0x80, noActivate = 0x08000000;
            SetWindowLong(handle, exStyle, GetWindowLong(handle, exStyle) | transparent | toolWindow | noActivate);
        }

        public void Play(int volume)
        {
            if (Playing) return;
            var bounds = Forms.Screen.FromPoint(Forms.Cursor.Position).Bounds;
            const uint noActivate = 0x10;
            SetWindowPos(handle, new IntPtr(-1), bounds.Left, bounds.Top, bounds.Width, bounds.Height, noActivate);
            picture.ImageSource = clip.Frames[0];
            overlay.Show();
            clock.Restart();
            end.Start();
            CompositionTarget.Rendering += Render;
            if (volume == 0) return;
            audio = GCHandle.Alloc(clip.AtVolume(volume), GCHandleType.Pinned);
            const uint asyncPlay = 1, noDefault = 2, memory = 4;
            if (!PlaySound(audio.AddrOfPinnedObject(), IntPtr.Zero, asyncPlay | noDefault | memory))
            {
                audio.Free();
                AudioFailed?.Invoke();
            }
        }

        private void Render(object sender, EventArgs args)
        {
            double elapsed = clock.Elapsed.TotalSeconds;
            if (elapsed >= clip.Duration)
            {
                Stop();
                return;
            }
            int index = Math.Min(clip.Frames.Length - 1, (int)(elapsed * clip.FrameRate));
            if (picture.ImageSource != clip.Frames[index]) picture.ImageSource = clip.Frames[index];
        }

        public void Stop()
        {
            if (!Playing) return;
            CompositionTarget.Rendering -= Render;
            end.Stop();
            clock.Reset();
            overlay.Hide();
            picture.ImageSource = null;
            if (audio.IsAllocated)
            {
                PlaySound(IntPtr.Zero, IntPtr.Zero, 0);
                audio.Free();
            }
        }

        public void Dispose()
        {
            Stop();
            overlay.Close();
        }
    }
}
