using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace CursorSeam
{
    internal static partial class Preferences
    {
        internal const int BackupLimit = 30;

        internal static string BackupDirectory(string path)
        {
            return Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + "-backups");
        }

        private static IEnumerable<XElement> Profiles(XElement layout)
        {
            if (layout.Name != "layout") yield break;
            yield return layout;
            foreach (var profile in layout.Elements("profiles").Elements("layout")) yield return profile;
        }

        // A missing EDID can make several different monitors look like the same port.
        // Never choose or overwrite a profile arbitrarily in that case.
        private static XElement[] FindProfile(XElement layout, List<Display> current)
        {
            XElement[] result = null;
            foreach (var profile in Profiles(layout))
            {
                var candidate = MonitorIdentity.Match(profile, current);
                if (candidate == null) continue;
                if (result != null) throw new IOException("Ambiguous monitor configuration.");
                result = candidate;
            }
            return result;
        }

        private static XElement ReadForUpdate(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                XElement layout = XElement.Load(path);
                if (layout.Name != "layout") throw new IOException("Invalid CursorSeam layout.");
                return layout;
            }
            catch (System.Xml.XmlException e) { throw new IOException("Invalid CursorSeam layout.", e); }
        }

        // Record legacy identities while the monitor is still present. A read-only settings
        // directory must not prevent the already matched layout from being used.
        private static void RememberKeys(string path, XElement layout, XElement[] entries, List<Display> loaded)
        {
            XElement previous = null;
            for (int i = 0; i < entries.Length; i++)
            {
                if (loaded[i].SerialKey == null || ((string)entries[i].Attribute("serialKey") == loaded[i].SerialKey &&
                    (string)entries[i].Attribute("id") == loaded[i].Id)) continue;
                if (previous == null) previous = new XElement(layout);
                entries[i].SetAttributeValue("serialKey", loaded[i].SerialKey);
                entries[i].SetAttributeValue("id", loaded[i].Id);
            }
            if (previous == null) return;
            try { SaveWithBackup(path, previous, layout); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static void SaveWithBackup(string path, XElement previous, XElement layout)
        {
            if (XElement.DeepEquals(previous, layout)) return;
            if (previous != null) BackUpPrevious(path, previous);
            SaveDocument(path, layout);
        }

        private static void BackUpPrevious(string path, XElement previous)
        {
            var snapshot = new XElement(previous);
            if (snapshot.Element("settings") == null)
                snapshot.Add(CreateAppSettings(LoadAppPreferences(Path.ChangeExtension(path, ".settings.xml"))));
            string directory = BackupDirectory(path);
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff", System.Globalization.CultureInfo.InvariantCulture);
            string name = "auto-" + stamp + "-" + Guid.NewGuid().ToString("N") + "." + SettingsBackup.Extension;
            SettingsBackup.Write(Path.Combine(directory, name), snapshot);
            try
            {
                var files = new DirectoryInfo(directory).GetFiles("auto-*." + SettingsBackup.Extension)
                    .Where(f => System.Text.RegularExpressions.Regex.IsMatch(f.Name, @"^auto-\d{8}-\d{6}-\d{7}-[a-f0-9]{32}\.cursorseam$"))
                    .OrderByDescending(f => f.LastWriteTimeUtc).ThenByDescending(f => f.Name, StringComparer.Ordinal);
                foreach (var file in files.Skip(BackupLimit)) file.Delete();
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
