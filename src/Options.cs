using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Foxy
{
    internal sealed class Options
    {
        public int Volume = 20;
        public int Odds = 100000;
        public bool Enabled;
        public LanguageMode Language;
        public UiText Text => UiText.For(Language, CultureInfo.CurrentUICulture);
        public static string FileName => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FoxyJumpscare", "settings.txt");

        public static bool ParseOdds(string text, out int odds)
        {
            text = text.Replace(" ", "").Replace("\u00a0", "").Replace("\u202f", "");
            if (text.Contains(",") && Regex.IsMatch(text, @"\A[0-9]{1,3}(,[0-9]{3})+\z"))
                text = text.Replace(",", "");
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out odds) && odds > 0;
        }

        public static Options Load(string path)
        {
            try
            {
                string[] lines = File.ReadAllLines(path);
                if (lines.Length >= 3 && ParseOdds(lines[0], out int odds) &&
                    int.TryParse(lines[1], out int volume) && volume >= 0 && volume <= 100 &&
                    bool.TryParse(lines[2], out bool enabled))
                {
                    var result = new Options { Odds = odds, Volume = volume, Enabled = enabled };
                    if (lines.Length > 3 && Enum.TryParse(lines[3], out LanguageMode mode) &&
                        Enum.IsDefined(typeof(LanguageMode), mode)) result.Language = mode;
                    return result;
                }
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
                File.WriteAllLines(temp, new[] { Odds.ToString(), Volume.ToString(), Enabled.ToString(), Language.ToString() });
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
