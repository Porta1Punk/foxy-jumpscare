using System;
using System.IO;
using System.Reflection;
using System.Security;
using Microsoft.Win32;

namespace Foxy
{
    internal sealed class Startup
    {
        private const string Name = "FoxyJumpscare";
        private readonly string keyPath;
        private readonly string command = "\"" + Assembly.GetExecutingAssembly().Location + "\" --startup";

        public Startup(string keyPath = @"Software\Microsoft\Windows\CurrentVersion\Run")
        {
            this.keyPath = keyPath;
        }

        // Read Windows' registration each time, so moving the EXE or removing
        // its entry outside the app doesn't leave a stale preference.
        public bool? Read()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(keyPath);
                return string.Equals(key?.GetValue(Name) as string, command, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (AccessError(ex)) { return null; }
        }

        public bool Set(bool enabled)
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(keyPath);
                if (enabled)
                {
                    if (command.Length > 260) return false;
                    key.SetValue(Name, command, RegistryValueKind.String);
                }
                else if (string.Equals(key.GetValue(Name) as string, command, StringComparison.OrdinalIgnoreCase))
                {
                    key.DeleteValue(Name, false);
                }
                return Read() == enabled;
            }
            catch (Exception ex) when (AccessError(ex)) { return false; }
        }

        private static bool AccessError(Exception ex) =>
            ex is UnauthorizedAccessException || ex is SecurityException || ex is IOException;
    }
}
