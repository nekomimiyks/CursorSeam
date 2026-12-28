using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace CursorSeam
{
    internal static class MonitorIdentity
    {
        // Use the product and serial, not the connector, resolution or mutable EDID extension blocks.
        internal static string FromEdid(byte[] edid)
        {
            if (edid == null || edid.Length < 128) return null;
            string serial = "";
            for (int i = 54; i <= 108; i += 18)
            {
                if (edid[i] != 0 || edid[i + 1] != 0 || edid[i + 2] != 0 || edid[i + 3] != 0xff) continue;
                string text = Encoding.ASCII.GetString(edid, i + 5, 13).Split('\0', '\n', '\r')[0].Trim().ToUpperInvariant();
                if (text.Length > 0 && text.Any(char.IsLetterOrDigit) && text.Any(c => c != '0') &&
                    text != "UNKNOWN" && text != "NONE" && text != "N/A" && text != "SERIAL NUMBER")
                    serial = text;
            }
            uint number = BitConverter.ToUInt32(edid, 12);
            if (number == uint.MaxValue || number == 0x01010101) number = 0;
            if (number == 0 && serial.Length == 0) return null;
            string key = BitConverter.ToString(edid, 8, 4) + ":" + number.ToString("X8") + ":" + serial;
            using (var hash = SHA256.Create())
                return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(key)));
        }

        // Older layouts contain just the device path. Windows often retains the old port's EDID.
        private static string SavedKey(XElement entry)
        {
            return (string)entry.Attribute("serialKey") ?? FromEdid(Windows.ReadEdid((string)entry.Attribute("id")));
        }

        internal static XElement[] Match(XElement layout, List<Display> current)
        {
            var saved = layout.Elements("display").ToList();
            if (layout.Name != "layout" || saved.Count != current.Count || saved.Count == 0) return null;
            var keys = saved.ToDictionary(entry => entry, SavedKey);
            var result = new XElement[current.Count];
            for (int i = 0; i < current.Count; i++)
            {
                Display d = current[i];
                // An exact connector is only trusted when it does not contradict a known serial.
                XElement entry = saved.FirstOrDefault(e => string.Equals((string)e.Attribute("id"), d.Id, StringComparison.OrdinalIgnoreCase)
                    && (keys[e] == null || d.SerialKey == null || keys[e] == d.SerialKey));
                if (entry == null && d.SerialKey != null && current.Count(other => other.SerialKey == d.SerialKey) == 1 &&
                    keys.Values.Count(k => k == d.SerialKey) == 1)
                    entry = saved.FirstOrDefault(e => keys[e] == d.SerialKey);
                bool portrait;
                if (entry == null || !bool.TryParse((string)entry.Attribute("portrait"), out portrait) ||
                    portrait != (d.Pixels.Width < d.Pixels.Height)) return null;
                result[i] = entry;
                saved.Remove(entry);
            }
            return result;
        }
    }
}
