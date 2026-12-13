using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;

namespace Foxy
{
    internal sealed class Options
    {
        public int Volume = 20;
        public int Odds = 100000;
        public bool Enabled;
        public static string FileName => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FoxyJumpscare", "settings.txt");

        public static bool ParseOdds(string text, out int odds) =>
            int.TryParse(text.Replace(" ", "").Replace("\u00a0", "").Replace("\u202f", ""),
                         NumberStyles.None, CultureInfo.InvariantCulture, out odds) && odds > 0;

        public static Options Load(string path)
        {
            try
            {
                string[] lines = File.ReadAllLines(path);
                if (lines.Length == 3 && ParseOdds(lines[0], out int odds) &&
                    int.TryParse(lines[1], out int volume) && volume >= 0 && volume <= 100 &&
                    bool.TryParse(lines[2], out bool enabled))
                    return new Options { Odds = odds, Volume = volume, Enabled = enabled };
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return new Options();
        }

        public bool Save(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp = path + ".tmp";
                File.WriteAllLines(temp, new[] { Odds.ToString(), Volume.ToString(), Enabled.ToString() });
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        public static bool Roll(int odds, RandomNumberGenerator rng)
        {
            // Reject the incomplete final group so each remainder is equally likely.
            var bytes = new byte[4];
            long limit = (1L << 32) / odds * odds;
            uint n;
            do
            {
                rng.GetBytes(bytes);
                n = BitConverter.ToUInt32(bytes, 0);
            } while (n >= limit);
            return n % odds == 0;
        }
    }
}
