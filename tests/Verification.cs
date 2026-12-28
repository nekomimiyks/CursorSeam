using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Xml.Linq;
using CursorSeam;

internal static class Verification
{
    [DllImport("user32.dll")] private static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] private static extern bool GetClipCursor(out Rectangle value);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out Rectangle value);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] private static extern bool GetLayeredWindowAttributes(IntPtr window, out uint key, out byte opacity, out uint flags);
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr window, int id);
    [StructLayout(LayoutKind.Sequential)]
    private struct RawDevice { public ushort Page, Usage; public uint Flags; public IntPtr Window; }
    [DllImport("user32.dll")] private static extern uint GetRegisteredRawInputDevices([Out] RawDevice[] devices, ref uint count, uint size);

    private static IntPtr RegisteredMouseWindow()
    {
        uint count = 0, size = (uint)Marshal.SizeOf(typeof(RawDevice));
        if (GetRegisteredRawInputDevices(null, ref count, size) == uint.MaxValue) throw new InvalidOperationException("Raw Input query");
        if (count == 0) return IntPtr.Zero;
        var devices = new RawDevice[count];
        if (GetRegisteredRawInputDevices(devices, ref count, size) == uint.MaxValue) throw new InvalidOperationException("Raw Input read");
        return devices.FirstOrDefault(d => d.Page == 1 && d.Usage == 2).Window;
    }

    private static void Check(bool passed, string name)
    {
        if (!passed)
        {
            Console.Error.WriteLine("FAIL " + name);
            throw new InvalidOperationException(name);
        }
        Console.WriteLine("OK " + name);
    }

    private static void CreateHandles(Control control)
    {
        GC.KeepAlive(control.Handle);
        control.PerformLayout();
        foreach (Control child in control.Controls) CreateHandles(child);
    }

    private static bool IsSkyIcon(Icon icon)
    {
        using (Bitmap bitmap = icon.ToBitmap())
        {
            Color center = bitmap.GetPixel(bitmap.Width * 6 / 24, bitmap.Height * 8 / 24);
            int right = bitmap.Width - 1, bottom = bitmap.Height - 1;
            return bitmap.GetPixel(0, 0).A == 0 && bitmap.GetPixel(right, 0).A == 0 &&
                bitmap.GetPixel(0, bottom).A == 0 && bitmap.GetPixel(right, bottom).A == 0 &&
                center.A == 255 && Math.Abs(center.R - 164) <= 3 && Math.Abs(center.G - 224) <= 3 && Math.Abs(center.B - 255) <= 3;
        }
    }

    private static void Preview(Form form, string path)
    {
        using (var bitmap = new Bitmap(form.Width, form.Height))
        {
            form.DrawToBitmap(bitmap, new Rectangle(0, 0, form.Width, form.Height));
            bitmap.Save(path);
        }
    }

    private static bool FitsInParents(Control control, Form form)
    {
        while (control != form)
        {
            if (control.Parent == null || !control.Parent.ClientRectangle.Contains(control.Bounds)) return false;
            control = control.Parent;
        }
        return true;
    }

    private static void CheckButtonPaint()
    {
        using (var panel = new Panel { BackColor = BoardStyle.Surface })
        using (var button = new BoardButton("StopCorrection", false) { Size = new Size(140, 42) })
        using (var bitmap = new Bitmap(140, 42))
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            panel.Controls.Add(button);
            button.AutoSize = false;
            button.Size = bitmap.Size;
            graphics.Clear(Color.Magenta);
            using (var args = new PaintEventArgs(graphics, button.ClientRectangle))
                typeof(BoardButton).GetMethod("OnPaint", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(button, new object[] { args });
            int surface = BoardStyle.Surface.ToArgb();
            Check(bitmap.GetPixel(139, 21).ToArgb() == surface && bitmap.GetPixel(70, 41).ToArgb() == surface &&
                  bitmap.GetPixel(139, 41).ToArgb() == surface, "button repaint clears the right, bottom and bottom-right pixels");
        }
    }

    private static void CheckFourDisplaySnapping()
    {
        // Geometry from the supplied four-display screenshot, using the visible ruler edges.
        var one = new RectangleF(360, 282, 234, 416);
        var two = new RectangleF(594, 329, 494, 278);
        var three = new RectangleF(594, 50, 494, 279);
        var four = new RectangleF(125, 282, 235, 416);
        var neighbors = new[] { four, two, three };
        var moved = one;
        moved.Y = 323;
        Check(Layout.SnapToNeighbor(moved, neighbors, 22, true).Top == two.Top, "a flush left display cannot hide the top edge of display 2");
        moved.Y = 57;
        Check(Layout.SnapToNeighbor(moved, neighbors, 22, true).Top == three.Top, "display 1 also aligns with the top edge of display 3");
        moved.Y = 195;
        Check(Layout.SnapToNeighbor(moved, neighbors, 22, true).Bottom == two.Bottom, "display 1 aligns with the bottom edge of display 2");
        moved.Y = -82;
        Check(Layout.SnapToNeighbor(moved, neighbors, 22, true).Bottom == three.Bottom, "display 1 aligns with the bottom edge of display 3");

        var bottom = new Point(0, 1);
        var centered = new PointF(0.5f, 0);
        RectangleF resized = Layout.ResizeProportionally(one, bottom, new PointF(0, -93), centered);
        RectangleF snapped = Layout.SnapResize(one, resized, bottom, centered, neighbors, 22);
        Check(Math.Abs(snapped.Bottom - two.Bottom) < 0.01f && snapped.Top == one.Top &&
            Math.Abs(snapped.Width / snapped.Height - one.Width / one.Height) < 0.0001f,
            "bottom handle snaps live to display 2 without changing aspect ratio or the opposite edge");
        var corner = new Point(1, 1);
        resized = Layout.ResizeProportionally(one, corner, new PointF(-54, -93), PointF.Empty);
        snapped = Layout.SnapResize(one, resized, corner, PointF.Empty, neighbors, 22);
        Check(Math.Abs(snapped.Bottom - two.Bottom) < 0.01f && snapped.Location == one.Location &&
            Math.Abs(snapped.Width / snapped.Height - one.Width / one.Height) < 0.0001f,
            "corner scaling snaps even when shrinking opens a gap to the neighboring screen");
    }

    private static void MouseEvent(LayoutView view, string method, int x, int y)
    {
        typeof(LayoutView).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(view, new object[] { new MouseEventArgs(MouseButtons.Left, 1, x, y, 0) });
    }

    private static void CheckResizeInteraction()
    {
        var display = new Display { Id = "test", Name = "Test", Number = 1, Estimated = true, Area = new RectangleF(0, 0, 600, 340) };
        using (var view = new LayoutView { Size = new Size(680, 420) })
        {
            view.SetDisplays(new System.Collections.Generic.List<Display> { display });
            view.SetResizeMode(true);
            int commits = 0;
            view.EditCommitted += () => commits++;
            MouseEvent(view, "OnMouseDown", 340, 40);
            MouseEvent(view, "OnMouseMove", 340, 74);
            Check(view.IsDragging && commits == 0 && Math.Abs(view.Model.Displays[0].Area.Width - 540) < 0.01f, "edge drag updates preview without applying");
            var preview = view.Model;
            MouseEvent(view, "OnMouseMove", 340, 74);
            Check(view.Model == preview, "an identical drag sample keeps the existing preview model");
            MouseEvent(view, "OnMouseUp", 340, 74);
            Check(!view.IsDragging && commits == 1 && !display.Estimated, "release commits the new size once");
            RectangleF committed = display.Area;
            MouseEvent(view, "OnMouseDown", 340, 40);
            MouseEvent(view, "OnMouseMove", 340, 60);
            view.SetResizeMode(false);
            Check(commits == 1 && display.Area == committed, "ending resize mode cancels an unfinished drag");
        }
    }

    private static void CheckResizeGrip(int x, int y, int dx, int dy, float expectedWidth, float expectedHeight, string name)
    {
        var display = new Display { Id = "test", Name = "Test", Number = 1, Area = new RectangleF(0, 0, 600, 340) };
        using (var view = new LayoutView { Size = new Size(680, 420) })
        {
            view.SetDisplays(new List<Display> { display });
            view.SetResizeMode(true);
            MouseEvent(view, "OnMouseDown", x, y);
            MouseEvent(view, "OnMouseMove", x + dx, y + dy);
            MouseEvent(view, "OnMouseUp", x + dx, y + dy);
            Check(Math.Abs(display.Area.Width - expectedWidth) < 0.02f && Math.Abs(display.Area.Height - expectedHeight) < 0.02f, name);
        }
    }

    private sealed class RestoreProbe : NativeWindow, IDisposable
    {
        internal bool Received;

        internal RestoreProbe()
        {
            CreateHandle(new CreateParams());
            InstanceWindow.Mark(Handle);
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == InstanceWindow.RestoreMessage) Received = true;
            base.WndProc(ref message);
        }

        public void Dispose()
        {
            InstanceWindow.Unmark(Handle);
            DestroyHandle();
        }
    }

    private static void CheckArchive()
    {
        string directory = Path.Combine(Path.GetTempPath(), "CursorSeam-archive-" + Guid.NewGuid());
        Directory.CreateDirectory(directory);
        string layout = Path.Combine(directory, "layout.xml"), settings = Path.Combine(directory, "layout.settings.xml");
        try
        {
            File.WriteAllText(layout, "layout to preserve");
            Preferences.SaveAppPreferences(settings, false, "ko");
            Preferences.ArchiveSettings(layout, settings);
            string backup = Directory.GetDirectories(directory, "backup-*").Single();
            AppPreferences defaults = Preferences.LoadAppPreferences(settings);
            Check(!File.Exists(layout) && !File.Exists(settings) && defaults.TrayResident && defaults.Language == "",
                "reset removes active settings and restores the tray and Windows language defaults");
            AppPreferences archived = Preferences.LoadAppPreferences(Path.Combine(backup, "layout.settings.xml"));
            Check(File.ReadAllText(Path.Combine(backup, "layout.xml")) == "layout to preserve" &&
                !archived.TrayResident && archived.Language == "ko", "reset retains both previous settings in the backup");
        }
        finally
        {
            File.Delete(layout);
            File.Delete(settings);
            foreach (string backup in Directory.GetDirectories(directory, "backup-*"))
            {
                File.Delete(Path.Combine(backup, "layout.xml"));
                File.Delete(Path.Combine(backup, "layout.settings.xml"));
                Directory.Delete(backup);
            }
            Directory.Delete(directory);
        }
    }

    private static void CheckSettingsBackup()
    {
        string directory = Path.Combine(Path.GetTempPath(), "CursorSeam-backup-test-" + Guid.NewGuid());
        Directory.CreateDirectory(directory);
        string layout = Path.Combine(directory, "layout.xml");
        string legacy = Path.Combine(directory, "layout.settings.xml");
        string backup = Path.Combine(directory, "backup.cursorseam");
        var screen = new Display { Id = "sample", Pixels = new Rectangle(0, 0, 1920, 1080), Area = new RectangleF(0, 15, 600, 337.5f) };
        var displays = new List<Display> { screen };
        try
        {
            Preferences.Save(layout, displays);
            Preferences.SaveAppPreferences(legacy, false, "ko");
            var before = Preferences.LoadAppPreferences(layout, legacy);
            Check(!before.TrayResident && before.Language == "ko", "existing layout upgrades retain the legacy tray and language settings");
            new SettingsBackup(displays, before).Export(backup);
            new SettingsBackup(displays, before).Export(backup);
            var factory = screen.Copy();
            factory.Area = new RectangleF(0, 0, 500, 280);
            var restored = SettingsBackup.Read(backup, new List<Display> { factory });
            Check(restored.Displays.Single().Area == screen.Area && !restored.Preferences.TrayResident && restored.Preferences.Language == "ko",
                "backup export, replacement and import preserve layout, tray and language");
            Preferences.Save(layout, restored.Displays, restored.Preferences);
            Preferences.UpdateAppPreferences(layout, new AppPreferences { TrayResident = true, Language = "fr" });
            Check(Preferences.Load(layout, new List<Display> { factory }).Single().Area == screen.Area &&
                Preferences.LoadAppPreferences(layout, legacy).Language == "fr", "updating a preference after restore keeps the saved layout");
            try
            {
                factory.Id = "another-monitor";
                SettingsBackup.Read(backup, new List<Display> { factory });
                Check(false, "restore rejects a mismatched monitor");
            }
            catch (InvalidDataException) { Check(true, "restore rejects a mismatched monitor"); }
            File.WriteAllText(backup, "<!DOCTYPE CursorSeamBackup [<!ENTITY x SYSTEM 'file:///does-not-exist'>]><CursorSeamBackup version='1'>&x;</CursorSeamBackup>");
            try
            {
                SettingsBackup.Read(backup, displays);
                Check(false, "restore rejects external XML entities");
            }
            catch (System.Xml.XmlException) { Check(true, "restore rejects external XML entities"); }
            Check(Preferences.LoadAppPreferences(layout, legacy).Language == "fr", "rejected imports leave the active settings intact");
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static void CheckProfiles()
    {
        var edid = new byte[128];
        edid[8] = 17;
        Check(MonitorIdentity.FromEdid(edid) == null && MonitorIdentity.FromEdid(new byte[40]) == null,
            "EDID without a serial does not identify a device");
        edid[57] = 0xff;
        System.Text.Encoding.ASCII.GetBytes("SERIAL1\n").CopyTo(edid, 59);
        string key = MonitorIdentity.FromEdid(edid);
        edid[127]++;
        Check(key != null && !key.Contains("SERIAL1") && MonitorIdentity.FromEdid(edid) == key,
            "serial key does not store raw serial or depend on a checksum");
        edid[65]++;
        Check(MonitorIdentity.FromEdid(edid) != key, "different serials identify two of the same model");
        edid[57] = 0;
        edid[12] = 42;
        string otherKey = MonitorIdentity.FromEdid(edid);
        Check(otherKey != null && otherKey != key, "numeric-only EDID serial supported");
        var a = new Display { Id = "one", SerialKey = key, Pixels = new Rectangle(0, 0, 1920, 1080), Area = new RectangleF(0, -48, 864, 485) };
        var b = new Display { Id = "two", SerialKey = otherKey, Pixels = new Rectangle(-1920, 0, 1920, 1080), Area = new RectangleF(-508, 70, 508, 286) };
        var pair = new List<Display> { a, b };
        var settings = new AppPreferences { Language = "ja", TrayResident = false, CheckUpdates = false };
        var layout = Preferences.CreateLayout(pair, settings);
        var moved = new List<Display> { b.Copy(), a.Copy() };
        moved[0].Id = "three";
        moved[0].Area = RectangleF.Empty;
        moved[1].Area = RectangleF.Empty;
        var match = Preferences.MatchLayout(layout, moved);
        Check(match[0].Area == b.Area && match[1].Area == a.Area && match[0].Id == "three",
            "reordered monitors and a port change restore both calibrated areas using current IDs");
        moved[0].Id = a.Id;
        moved[1].Id = b.Id;
        Check(Preferences.MatchLayout(layout, moved)[0].Area == b.Area, "port swap follows hardware, not old port IDs");
        moved[0].SerialKey = key;
        Check(Preferences.MatchLayout(layout, moved) == null, "duplicate serial cannot be guessed after a port change");
        moved[0].SerialKey = otherKey;
        var replacement = b.Copy();
        replacement.SerialKey = "replacement";
        Check(Preferences.MatchLayout(layout, new List<Display> { a, replacement }) == null,
            "a replacement display on the same port is a new configuration");
        var unknown = b.Copy();
        unknown.SerialKey = null;
        unknown.Id = "new";
        Check(Preferences.MatchLayout(layout, new List<Display> { a, unknown }) == null,
            "a changed path without serial does not match by name alone");
        string directory = Path.Combine(Path.GetTempPath(), "CursorSeam-profiles-" + Guid.NewGuid());
        string path = Path.Combine(directory, "layout.xml");
        string backups = Preferences.BackupDirectory(path);
        Directory.CreateDirectory(directory);
        try
        {
            var legacy = new XElement(layout);
            legacy.Elements("display").Attributes("serialKey").Remove();
            legacy.Save(path);
            var loaded = Preferences.Load(path, pair, true);
            Check(loaded != pair && XElement.Load(path).Elements("display").All(e => e.Attribute("serialKey") != null),
                "first successful legacy load learns serial keys");
            Preferences.Load(path, pair, true);
            Check(Directory.GetFiles(backups).Length == 1, "unchanged loads do not churn backups");
            Check(Preferences.Load(path, moved)[0].Area == b.Area, "saved identity survives a changed port after migration");
            string replacedPath = Path.Combine(directory, "same-port.xml");
            Preferences.Save(replacedPath, new List<Display> { b }, settings);
            replacement.Area.X = 250;
            Preferences.Save(replacedPath, new List<Display> { replacement }, settings);
            var missingSerial = new List<Display> { b.Copy() };
            missingSerial[0].SerialKey = null;
            string intact = File.ReadAllText(replacedPath);
            Check(Preferences.Load(replacedPath, missingSerial) == missingSerial, "no guessing between profiles on a reused port");
            try { Preferences.Save(replacedPath, missingSerial, settings); Check(false, "ambiguous update must not replace profiles"); }
            catch (IOException) { Check(File.ReadAllText(replacedPath) == intact, "missing EDID cannot erase two stored profiles"); }
            Check(Preferences.Load(replacedPath, new List<Display> { b.Copy() })[0].Area == b.Area &&
                Preferences.Load(replacedPath, new List<Display> { replacement.Copy() })[0].Area == replacement.Area,
                "both monitors on a shared port retain their individual calibration");
            string blocked = Path.Combine(directory, "blocked.xml");
            Preferences.Save(blocked, pair, settings);
            File.WriteAllText(Preferences.BackupDirectory(blocked), "blocked");
            string unchanged = File.ReadAllText(blocked);
            try { Preferences.Save(blocked, moved, settings); Check(false, "blocked backup must not allow overwrite"); }
            catch (IOException) { Check(File.ReadAllText(blocked) == unchanged, "backup failure leaves the active file untouched"); }
            var single = new List<Display> { a.Copy() };
            single[0].Area = new RectangleF(0, 0, 500, 300);
            Check(Preferences.Load(path, single, true) == single && Directory.GetFiles(backups).Length == 1,
                "transient disconnect does not write a default layout");
            Preferences.Save(path, single, settings);
            var portrait = single[0].Copy();
            portrait.Pixels = new Rectangle(0, 0, 1080, 1920);
            portrait.Area = new RectangleF(2, 2, 300, 500);
            Preferences.Save(path, new List<Display> { portrait }, settings);
            Check(Preferences.Load(path, single) != single && Preferences.Load(path, single)[0].Area == single[0].Area &&
                Preferences.Load(path, moved)[0].Area == b.Area, "one, two and portrait configurations stay independent");
            var swapped = Preferences.Load(path, moved);
            swapped[1].Area = new RectangleF(4, 0, 522, 320);
            Preferences.Save(path, swapped, settings);
            Check(XElement.Load(path).Elements("profiles").Elements("layout").Count() == 2 &&
                Preferences.Load(path, pair)[0].Area == swapped[1].Area && Preferences.Load(path, single)[0].Area == single[0].Area,
                "editing a reconnected pair updates only that profile");
            Preferences.UpdateAppPreferences(path, new AppPreferences { Language = "en" });
            var last = Directory.GetFiles(backups).OrderBy(p => p, StringComparer.Ordinal).Last();
            var prior = SettingsBackup.Read(last, pair);
            Check(prior.Displays[0].Area == swapped[1].Area && !prior.Preferences.TrayResident &&
                prior.Preferences.CheckUpdates == false && prior.Preferences.Language == "ja" &&
                SettingsBackup.Read(last, single).Displays[0].Area == single[0].Area, "automatic snapshot imports the previous preferences and matching profile");
            string manual = Path.Combine(backups, "auto-manual.cursorseam");
            new SettingsBackup(pair, settings).Export(manual);
            for (int i = 0; i < Preferences.BackupLimit; i++)
            {
                single[0].Area.X = i + 1;
                Preferences.Save(path, single, settings);
            }
            Preferences.ArchiveSettings(path, Path.ChangeExtension(path, ".settings.xml"));
            Check(!File.Exists(path) && File.Exists(manual) && Directory.GetFiles(backups).Length == Preferences.BackupLimit + 1 &&
                SettingsBackup.Read(Directory.GetFiles(backups, "auto-2*").OrderBy(p => p, StringComparer.Ordinal).Last(), single)
                    .Displays[0].Area == single[0].Area, "reset and backup rotation preserve last settings and manual exports");
            File.WriteAllText(path, "<broken");
            try { Preferences.Save(path, pair, settings); Check(false, "bad XML must not be overwritten"); }
            catch (IOException) { Check(File.ReadAllText(path) == "<broken", "unreadable settings retained intact"); }
        }
        finally { Directory.Delete(directory, true); }
    }

    private static void CheckStartupRegistration()
    {
        const string executable = @"C:\Program Files\CursorSeam\CursorSeam.exe";
        string command = StartupRegistration.Command(executable);
        Check(command == "\"" + executable + "\" --startup", "startup command quotes the executable path and requests the tray launch");
    }

    private static void CheckHiddenStartup()
    {
        string path = Path.Combine(Path.GetTempPath(), "CursorSeam-hidden-" + Guid.NewGuid() + ".xml");
        string settings = Path.ChangeExtension(path, ".settings.xml");
        const BindingFlags lookup = BindingFlags.Instance | BindingFlags.NonPublic;
        try
        {
            Preferences.SaveAppPreferences(settings, false, "ja");
            using (var window = new MainWindow(path))
            using (var timer = new Timer { Interval = 50 })
            {
                Type type = typeof(MainWindow);
                var tray = (NotifyIcon)type.GetField("tray", lookup).GetValue(window);
                var shown = false;
                var hiddenAndResident = false;
                var closed = false;
                window.Shown += (sender, e) => shown = true;
                window.FormClosed += (sender, e) => closed = true;
                type.GetMethod("Pause", lookup).Invoke(window, new object[] { "test" });
                timer.Tick += (sender, e) =>
                {
                    timer.Stop();
                    hiddenAndResident = window.IsHandleCreated && !window.Visible && tray.Visible;
                    type.GetMethod("ExitApplication", lookup).Invoke(window, null);
                };
                timer.Start();
                Program.RunWindow(window, true);
                Check(hiddenAndResident && !shown, "startup message loop runs in the tray without ever showing the window");
                Check(closed, "the tray exit action ends the hidden startup message loop");
            }
        }
        finally { File.Delete(settings); }
    }

#if STORE_BUILD
    [DllImport("kernel32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int GetApplicationRestartSettings(IntPtr process, System.Text.StringBuilder command,
        ref uint length, out uint flags);

    private static void CheckPausedStoreRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), "CursorSeam-restart-" + Guid.NewGuid() + ".xml");
        using (var form = new MainWindow(path, true))
        using (var process = System.Diagnostics.Process.GetCurrentProcess())
        {
            // Standalone test process: exercise the packaged branch without deploying over a user's app.
            const BindingFlags lookup = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(MainWindow).GetField("hasPackageIdentity", lookup).SetValue(form, true);
            foreach (bool tray in new[] { true, false })
            {
                form.RegisterStoreRestart(tray);
                uint length = 256, flags;
                var command = new System.Text.StringBuilder((int)length);
                string expected = (tray ? "--startup " : "") + "--restart-paused";
                Check(GetApplicationRestartSettings(process.Handle, command, ref length, out flags) == 0 &&
                    flags == 11 && command.ToString() == expected, "Store restart preserves pause and visibility");
            }
            var monitor = new Display { Id = "test", Pixels = new Rectangle(0, 0, 1920, 1080),
                Area = new RectangleF(0, 0, 500, 281) };
            var detected = new List<Display> { monitor };
            typeof(MainWindow).GetMethod("LoadDisplays", lookup).Invoke(form, new object[] { detected });
            var committed = (List<Display>)typeof(MainWindow).GetField("committed", lookup).GetValue(form);
            var changed = committed.Select(d => d.Copy()).ToList();
            changed[0].Area = new RectangleF(37, 70, 600, 338);
            typeof(MainWindow).GetField("committed", lookup).SetValue(form, changed);
            try
            {
                bool cancellationPreservedEdits = false;
                using (var timer = new Timer { Interval = 40 })
                {
                    timer.Tick += (sender, e) =>
                    {
                        timer.Stop();
                        IntPtr closeApp = new IntPtr(1);
                        SendMessage(form.Handle, 0x11, IntPtr.Zero, closeApp);
                        SendMessage(form.Handle, 0x16, IntPtr.Zero, closeApp);
                        cancellationPreservedEdits = !form.IsDisposed && !File.Exists(path);
                        SendMessage(form.Handle, 0x16, new IntPtr(1), closeApp);
                    };
                    timer.Start();
                    Program.RunWindow(form, true);
                }
                Check(cancellationPreservedEdits, "cancelled update preserves the running calibration");
                Check(Preferences.Load(path, detected)[0].Area == changed[0].Area,
                    "confirmed update saves calibration and exits the tray message loop");
            }
            finally { File.Delete(path); }
        }
    }
#endif

    private static void CheckResizeRouting()
    {
        var left = new Display { Id = "left", Pixels = new Rectangle(-20000, 0, 1920, 1080), Area = new RectangleF(0, 0, 600, 340) };
        var right = new Display { Id = "right", Pixels = new Rectangle(-18080, 0, 1920, 1080), Area = new RectangleF(600, 0, 600, 340) };
        using (var view = new LayoutView { Size = new Size(1280, 420) })
        using (var router = new MouseRouter())
        {
            view.SetDisplays(new List<Display> { left, right });
            view.SetResizeMode(true);
            router.Start(view.Model, view.Handle);
            view.EditCommitted += () => router.Start(view.Model, view.Handle);
            var start = new Point(-18081, 270);
            var across = new Point(-18080, 270);
            Point target;
            Check(router.TryRoute(start, across, true, out target) && target == across, "initial crossing lands on the same pixel row");
            MouseEvent(view, "OnMouseDown", 639, 210);
            MouseEvent(view, "OnMouseMove", 579, 210);
            Check(router.TryRoute(start, across, true, out target) && target == across, "drag preview keeps the committed route active");
            MouseEvent(view, "OnMouseUp", 579, 210);
            Check(router.TryRoute(start, across, true, out target) && target == new Point(-18080, 297), "releasing an edge resize changes the active cursor landing point");
            Check(router.Active.AllDisplaysReachable && router.Active.Seams[0].Distance > 45, "resizing a shared edge retains a route across the resulting gap");
            router.Stop();
            Check(!router.TryRoute(start, across, true, out target), "stopping disables the route");
            router.Start(view.Model, view.Handle);
            Check(router.TryRoute(start, across, true, out target) && target.Y == 297, "resume uses the resized route");
        }
    }

    private static void CheckRoutingLifetime()
    {
        string path = Path.Combine(Path.GetTempPath(), "CursorSeam-lifetime-" + Guid.NewGuid() + ".xml");
        const BindingFlags lookup = BindingFlags.Instance | BindingFlags.NonPublic;
        var left = new Display { Id = "left", Pixels = new Rectangle(-30000, 0, 100, 100), Area = new RectangleF(0, 0, 100, 100) };
        var right = new Display { Id = "right", Pixels = new Rectangle(-29900, 0, 100, 100), Area = new RectangleF(100, 0, 100, 100) };
        using (var form = new MainWindow(path))
        {
            // Leave an already running instance's emergency shortcut in place.
            if (RegisterHotKey(form.Handle, 2, 0x4003, (uint)Keys.F10)) UnregisterHotKey(form.Handle, 2);
            else if (Marshal.GetLastWin32Error() == 1409)
            {
                Console.WriteLine("SKIP routing lifetime: emergency shortcut is in use");
                return;
            }
            typeof(MainWindow).GetMethod("LoadDisplays", lookup).Invoke(form, new object[] { new List<Display> { left, right } });
            typeof(MainWindow).GetMethod("ApplyLayout", lookup).Invoke(form, null);
            var router = (MouseRouter)typeof(MainWindow).GetField("router", lookup).GetValue(form);
            Check(router.Active != null && RegisteredMouseWindow() == form.Handle, "active routing targets the main window");
            using (var unused = new MouseRouter()) { }
            Check(RegisteredMouseWindow() == form.Handle, "disposing an unused router preserves the registered mouse window");
            var active = router.Active;
            var view = (LayoutView)typeof(MainWindow).GetField("view", lookup).GetValue(form);
            view.Selected.Area = new RectangleF(0, 300, 100, 100);
            view.RefreshLayout();
            typeof(Control).GetMethod("RecreateHandle", lookup).Invoke(form, null);
            Check(router.Active == active && RegisteredMouseWindow() == form.Handle && view.Model.Seams.Count == 0,
                "recreating the window rebinds the active route without adopting the preview");
        }
        Check(RegisteredMouseWindow() == IntPtr.Zero, "disposing the form directly unregisters the mouse");
    }

    private static void CheckConnectedRulers()
    {
        var main = new Display { Area = new RectangleF(-400, -100, 400, 300), Pixels = new Rectangle(-800, 0, 800, 600) };
        var right = new Display { Area = new RectangleF(0, -50, 240, 150), Pixels = new Rectangle(0, 0, 960, 600) };
        var top = new Display { Area = new RectangleF(-300, -250, 200, 150), Pixels = new Rectangle(-800, -450, 600, 450) };
        var model = new Layout(new[] { main, right, top });
        int normal = BoardStyle.RulerAccent.ToArgb(), connected = BoardStyle.RulerSeam.ToArgb();
        using (var ruler = new RulerOverlay(model.Displays[0], model.Seams))
        using (var bitmap = new Bitmap(800, 600))
        using (var g = Graphics.FromImage(bitmap))
        {
            int stroke = Math.Max(1, (int)Math.Round(g.DpiX / 96)), inset = stroke + 2;
            int x = bitmap.Width - 1 - inset;
            Func<int, int, int> color = (a, b) => bitmap.GetPixel(a, b).ToArgb();
            ruler.DrawRulers(g, bitmap.Size);
            Check(normal != connected && color(x, 60) == normal && color(x, 100) == connected &&
                color(x, 380) == connected && color(x, 400) == normal && color(inset, 200) == normal,
                "right ruler highlights only the shared height, including its first pixel");
            Check(color(120, inset) == normal && color(300, inset) == connected &&
                color(300, bitmap.Height - 1 - inset) == normal && color(660, inset) == normal,
                "top ruler handles negative monitor coordinates independently of the bottom");
            Check(color(x - 6 * stroke, 200) == connected && color(x - 6 * stroke, 480) == normal,
                "major ticks use the corresponding edge color");
            using (var other = new RulerOverlay(model.Displays[1], model.Seams))
            using (var otherBitmap = new Bitmap(960, 600))
            using (var otherGraphics = Graphics.FromImage(otherBitmap))
            {
                other.DrawRulers(otherGraphics, otherBitmap.Size);
                Check(otherBitmap.GetPixel(inset, 520).ToArgb() == connected &&
                    otherBitmap.GetPixel(959 - inset, 520).ToArgb() == normal,
                    "the opposite edge uses the neighbor's own physical size and resolution");
            }
            right.Area = new RectangleF(0, 50, 240, 150);
            model = new Layout(new[] { main, right, top });
            ruler.UpdateDisplay(model.Displays[0], model.Seams);
            ruler.DrawRulers(g, bitmap.Size);
            Check(color(x, 140) == normal && color(x, 540) == connected,
                "moving only the neighboring display updates a stationary ruler");
            right.Area = new RectangleF(0, -100, 160, 100);
            var lower = new Display { Area = new RectangleF(0, 100, 160, 100), Pixels = new Rectangle(0, 600, 640, 400) };
            model = new Layout(new[] { main, right, lower });
            ruler.UpdateDisplay(model.Displays[0], model.Seams);
            ruler.DrawRulers(g, bitmap.Size);
            Check(color(x, 100) == connected && color(x, 300) == normal && color(x, 500) == connected &&
                color(300, inset) == normal, "separate neighbors leave an unhighlighted gap and stale edges clear");
            main.Area = new RectangleF(-600, -100, 600, 450);
            model = new Layout(new[] { main, right });
            ruler.UpdateDisplay(model.Displays[0], model.Seams);
            ruler.DrawRulers(g, bitmap.Size);
            Check(color(x, 100) == connected && color(x, 160) == normal,
                "resizing a display rescales its shared edge");
            model = new Layout(new[] { top, main });
            ruler.UpdateDisplay(model.Displays[0], model.Seams);
            ruler.DrawRulers(g, top.Pixels.Size);
            Check(color(300, 449 - inset) == connected, "the upper display highlights its bottom edge");
        }
    }

    private static void CheckCorrectionControls(string previewPath)
    {
        string testSettings = Path.Combine(Path.GetTempPath(), "CursorSeam-layout-" + Guid.NewGuid() + ".xml");
        string traySettings = Path.ChangeExtension(testSettings, ".settings.xml");
        const BindingFlags lookup = BindingFlags.Instance | BindingFlags.NonPublic;
        Type window = typeof(MainWindow);
        try
        {
            using (var form = new MainWindow(testSettings))
            {
                CreateHandles(form);
                Preview(form, previewPath);
                var view = (LayoutView)window.GetField("view", lookup).GetValue(form);
                var correction = (Button)window.GetField("correction", lookup).GetValue(form);
                var undo = (Button)window.GetField("undo", lookup).GetValue(form);
                var save = (Button)window.GetField("save", lookup).GetValue(form);
                var measure = (Button)window.GetField("measure", lookup).GetValue(form);
                var resetButton = (Button)window.GetField("reset", lookup).GetValue(form);
                var trayOption = (CheckBox)window.GetField("trayPreference", lookup).GetValue(form);
                var startupOption = (CheckBox)window.GetField("startupPreference", lookup).GetValue(form);
                var tray = (NotifyIcon)window.GetField("tray", lookup).GetValue(form);
                IntPtr largeHandle = SendMessage(form.Handle, 0x007f, new IntPtr(1), IntPtr.Zero);
                Check(largeHandle != IntPtr.Zero && IsSkyIcon(Icon.FromHandle(largeHandle)), "window publishes the sky-blue icon to Windows");
                Check(tray.Icon.Width == AppIcons.TraySize() && IsSkyIcon(tray.Icon), "notification area receives the sky-blue icon at the taskbar DPI");
                Check(resetButton.Parent == undo.Parent && resetButton.Parent != save.Parent, "reset and undo share the placement-board toolbar");
                Check(trayOption.Checked && tray.Visible, "tray residence defaults to enabled");
                var close = new FormClosingEventArgs(CloseReason.UserClosing, false);
                window.GetMethod("OnFormClosing", lookup).Invoke(form, new object[] { close });
                Check(close.Cancel && !form.Visible, "closing the window keeps the application in the tray");
                trayOption.Checked = false;
                Check(!tray.Visible && !Preferences.LoadAppPreferences(testSettings, traySettings).TrayResident, "disabling the tray is saved");
                close = new FormClosingEventArgs(CloseReason.UserClosing, false);
                window.GetMethod("OnFormClosing", lookup).Invoke(form, new object[] { close });
                Check(!close.Cancel, "closing the window exits when tray residence is off");
                trayOption.Checked = true;
                Check(tray.Visible && Preferences.LoadAppPreferences(testSettings, traySettings).TrayResident, "tray residence can be enabled again");
                var languages = (BoardLanguagePicker)window.GetField("languageChoice", lookup).GetValue(form);
                var menu = (ContextMenuStrip)typeof(BoardLanguagePicker).GetField("choicesMenu", lookup).GetValue(languages);
                Action<string> selectLanguage = key => menu.Items.Cast<ToolStripMenuItem>().Single(item => (string)item.Tag == key).PerformClick();
                selectLanguage("en");
                Check(form.Text == "CursorSeam — Display layout" && resetButton.Text == "Restore defaults" &&
                    tray.ContextMenuStrip.Items[0].Text == "Open layout" && Preferences.LoadAppPreferences(testSettings, traySettings).Language == "en",
                    "language changes the live window and tray menu and is persisted");
                trayOption.Checked = false;
                Check(Preferences.LoadAppPreferences(testSettings, traySettings).Language == "en", "changing tray residence retains the chosen language");
                trayOption.Checked = true;
                selectLanguage("ja");
                MethodInfo toggle = window.GetMethod("ToggleCorrection", lookup);
                MethodInfo commit = window.GetMethod("CommitEdit", lookup);
                MethodInfo revert = window.GetMethod("UndoEdit", lookup);
                MethodInfo reset = window.GetMethod("RestoreDefaults", lookup);
                MethodInfo mode = window.GetMethod("SetResizeMode", lookup);
                MethodInfo finish = window.GetMethod("FinishCalibration", lookup);
                Func<RectangleF> diskArea = () => Preferences.Load(testSettings, view.Model.Displays).First(d => d.Id == view.Selected.Id).Area;
                toggle.Invoke(form, null);
                RectangleF initial = view.Selected.Area;
                view.Selected.Area = new RectangleF(initial.X + 100, initial.Y, initial.Width, initial.Height);
                view.RefreshLayout();
                commit.Invoke(form, null);
                view.Selected.Area = new RectangleF(initial.X + 200, initial.Y, initial.Width, initial.Height);
                view.RefreshLayout();
                commit.Invoke(form, null);
                Check(undo.Enabled, "undo is available while correction is paused");
                revert.Invoke(form, null);
                Check(undo.Enabled && view.Selected.Area.X == initial.X + 100, "undo retains earlier edits after the first click");
                revert.Invoke(form, null);
                Check(view.Selected.Area == initial, "second undo restores the starting layout");

                mode.Invoke(form, new object[] { true });
                view.Selected.Area = new RectangleF(initial.X + 50, initial.Y, initial.Width, initial.Height);
                view.RefreshLayout();
                commit.Invoke(form, null);
                reset.Invoke(form, null);
                finish.Invoke(form, new object[] { DialogResult.No });
                mode.Invoke(form, new object[] { true });
                view.Selected.Area = new RectangleF(initial.X + 70, initial.Y, initial.Width, initial.Height);
                view.RefreshLayout();
                commit.Invoke(form, null);
                finish.Invoke(form, new object[] { DialogResult.No });
                revert.Invoke(form, null);
                Check(view.Selected.Area.X == initial.X + 50, "discard keeps the most recent undo history");
                revert.Invoke(form, null);

                mode.Invoke(form, new object[] { true });
                view.Selected.Area = new RectangleF(initial.Location, new SizeF(initial.Width * 1.1f, initial.Height * 1.1f));
                view.RefreshLayout();
                commit.Invoke(form, null);
                RectangleF calibrated = view.Selected.Area;
                Check(save.Enabled && diskArea() == initial, "calibration is live but remains unsaved until requested");
                form.Size = form.MinimumSize;
                Check(measure.Parent.ClientRectangle.Contains(measure.Bounds) && save.Parent.ClientRectangle.Contains(save.Bounds),
                    "finish and save buttons fit the calibration toolbar at the minimum window size");
                string calibrationPreview = Path.Combine(Path.GetDirectoryName(previewPath), Path.GetFileNameWithoutExtension(previewPath) + "-adjusting.png");
                Preview(form, calibrationPreview);
                foreach (var language in UiText.Languages)
                {
                    selectLanguage(language.Key);
                    CreateHandles(form);
                    Check(new Control[] { resetButton, undo, measure, correction, save, languages, startupOption }.All(control => FitsInParents(control, form)),
                        "localized board controls fit at the minimum window size in " + language.Key);
                    Check(view.ClientSize.Height >= 100 && languages.Text == language.Value,
                        "layout canvas and language text remain usable in " + language.Key);
                    if (language.Key == "fr")
                        Preview(form, Path.Combine(Path.GetDirectoryName(previewPath), Path.GetFileNameWithoutExtension(previewPath) + "-fr.png"));
                }
                selectLanguage("ja");
                Check((bool)window.GetMethod("SaveLayout", lookup).Invoke(form, new object[] { true }) && diskArea() == calibrated && !save.Enabled,
                    "the save button stores the current calibration and clears the unsaved state");
                reset.Invoke(form, null);
                Check(view.Selected.Area == initial && diskArea() == calibrated && undo.Enabled, "reset in calibration is unsaved and undoable");
                Check(!(bool)finish.Invoke(form, new object[] { DialogResult.Cancel }) && view.ResizingEnabled && view.Selected.Area == initial,
                    "cancel leaves the pending calibration open");
                Check((bool)finish.Invoke(form, new object[] { DialogResult.No }) && !view.ResizingEnabled && view.Selected.Area == calibrated && diskArea() == calibrated,
                    "discard restores the last saved layout in the editor and router");
                mode.Invoke(form, new object[] { true });
                revert.Invoke(form, null);
                Check(view.Selected.Area == initial && !undo.Enabled, "discard restores the saved undo chain");
                view.Selected.Area = new RectangleF(initial.X + 20, initial.Y, initial.Width, initial.Height);
                view.RefreshLayout();
                commit.Invoke(form, null);
                finish.Invoke(form, new object[] { DialogResult.No });
                Check(view.Selected.Area == calibrated && undo.Enabled, "discard after a branched edit returns to the saved snapshot and history");
                mode.Invoke(form, new object[] { true });
                reset.Invoke(form, null);
                Check((bool)finish.Invoke(form, new object[] { DialogResult.Yes }) && !view.ResizingEnabled && diskArea() == initial,
                    "saving on finish persists the reset defaults");
                mode.Invoke(form, new object[] { true });
                var keyMessage = Message.Create(form.Handle, 0x0100, new IntPtr((int)Keys.Escape), IntPtr.Zero);
                MethodInfo commandKey = window.GetMethod("ProcessCmdKey", lookup);
                Check((bool)commandKey.Invoke(form, new object[] { keyMessage, Keys.Escape }) && !view.ResizingEnabled,
                    "Escape runs the finish-calibration action and exits a clean session without a prompt");

                foreach (var language in UiText.Languages)
                {
                    UiText.SelectLanguage(language.Key);
                    using (var dialog = new BoardPrompt("SavePromptTitle", "SavePromptMessage", "SaveSettings", "SavePromptDiscard", "SavePromptCancel"))
                    {
                        CreateHandles(dialog);
                        var content = (TableLayoutPanel)dialog.Controls[0];
                        var actions = (FlowLayoutPanel)content.GetControlFromPosition(0, 1);
                        Check(actions.Controls.Cast<Button>().Select(button => button.DialogResult)
                            .SequenceEqual(new[] { DialogResult.Yes, DialogResult.No, DialogResult.Cancel }), "save prompt offers all three actions in " + language.Key);
                        Check(actions.Controls.Cast<Button>().All(button => actions.ClientRectangle.Contains(button.Bounds)), "localized save buttons fit in " + language.Key);
                    }
                }
                UiText.SelectLanguage("ja");
                using (var dialog = new BoardPrompt("DeleteSettings", "DeleteSettingsPrompt", "DeleteSettings", null, "Cancel"))
                {
                    Check(dialog.CancelButton == dialog.AcceptButton && dialog.CancelButton.DialogResult == DialogResult.Cancel,
                        "the localized reset dialog defaults to cancel");
                }

                var detached = view.Model.Displays.Select(d => d.Copy()).ToList();
                for (int i = 0; i < detached.Count; i++) detached[i].Area = new RectangleF(1000 * i, 1000 * i, 300, 200);
                window.GetMethod("SetDisplays", lookup).Invoke(form, new object[] { detached });
                Check(view.Model.Seams.Count == 0 && correction.Enabled, "resume is clickable without any usable seam");
                toggle.Invoke(form, null);
                Check(correction.Enabled && correction.Text == UiText.Get("StopCorrection"), "resume leaves correction enabled and waiting for a seam");
                window.GetMethod("ExitApplication", lookup).Invoke(form, null);
            }
        }
        finally
        {
            File.Delete(testSettings);
            File.Delete(traySettings);
            string backups = Preferences.BackupDirectory(testSettings);
            if (Directory.Exists(backups)) Directory.Delete(backups, true);
        }
    }

#if !STORE_BUILD
    private static void CheckInstallerCache()
    {
        string temp = Path.Combine(Path.GetTempPath(), "CursorSeam-cache-test-" + Guid.NewGuid());
        string cache = Path.Combine(temp, "CursorSeam-Updates");
        string old = Path.Combine(cache, Guid.NewGuid().ToString("N"), "CursorSeam-Setup.exe");
        string recent = Path.Combine(cache, Guid.NewGuid().ToString("N"), "CursorSeam-Setup.exe");
        string manual = Path.Combine(temp, "Downloads", "CursorSeam-Setup.exe");
        try
        {
            foreach (string path in new[] { old, recent, manual })
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, "test");
            }
            File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-2));
            File.SetLastWriteTimeUtc(manual, DateTime.UtcNow.AddDays(-2));
            UpdateChecker.CleanInstallerCache(temp);
            Check(!Directory.Exists(Path.GetDirectoryName(old)) && File.Exists(recent) && File.Exists(manual),
                "installer cleanup removes stale cached setup and preserves recent or manually downloaded files");
        }
        finally { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
    }
#endif

    [STAThread]
    private static void Main(string[] args)
    {
        UiText.SelectLanguage("ja");
#if !STORE_BUILD
        CheckInstallerCache();
#endif
        Check(UiText.Get("SaveSettings") == "設定を保存", "localized Japanese text is embedded in the executable");
        Check(UiText.Resolve(CultureInfo.GetCultureInfo("zh-TW")) == "zh-Hant" && UiText.Resolve(CultureInfo.GetCultureInfo("zh-CN")) == "zh-Hans" &&
            UiText.Resolve(CultureInfo.GetCultureInfo("pt-PT")) == "pt-BR" && UiText.Resolve(CultureInfo.GetCultureInfo("nl-NL")) == "en",
            "Windows language matching resolves Chinese scripts, Portuguese regions and unsupported locales");
        var saveTranslations = new HashSet<string>();
        foreach (var language in UiText.Languages)
        {
            UiText.SelectLanguage(language.Key);
            saveTranslations.Add(UiText.Get("SaveSettings"));
            Check(UiText.Format("CorrectionActive", "Ctrl + Alt + F10").Contains("Ctrl + Alt + F10"), "shortcut placeholder resolves in " + language.Key);
        }
        Check(saveTranslations.Count == UiText.Languages.Length, "all nine UI languages have distinct embedded translations");
        UiText.SelectLanguage("ja");
        CheckFourDisplaySnapping();
        Rectangle work = new Rectangle(-3840, -120, 3840, 2120);
        Rectangle initialWindow = MainWindow.InitialBounds(work);
        Check(work.Contains(initialWindow) && initialWindow.Width >= 1500 && initialWindow.Height >= 950, "4K startup uses a larger centered window inside the work area");
        var smallWork = new Rectangle(0, 0, 600, 450);
        Check(smallWork.Contains(MainWindow.InitialBounds(smallWork)), "startup bounds fit a small display");
        CheckArchive();
        CheckSettingsBackup();
        CheckProfiles();

        var neighbor = new RectangleF(0, 0, 600, 340);
        var toRight = new RectangleF(603, 7, 300, 150);
        Check(Layout.SnapToNeighbor(toRight, new[] { neighbor }, 20, false).Location == new PointF(600, 7), "regular drag still attaches without lining up the top edge");
        Check(Layout.SnapToNeighbor(toRight, new[] { neighbor }, 20, true).Location == new PointF(600, 0), "Shift lines up the top edge of adjacent displays");
        toRight.Y = 194;
        Check(Layout.SnapToNeighbor(toRight, new[] { neighbor }, 20, true).Bottom == neighbor.Bottom, "Shift can also line up the bottom edge");
        var below = new RectangleF(8, 345, 300, 150);
        Check(Layout.SnapToNeighbor(below, new[] { neighbor }, 20, true).Location == new PointF(0, 340), "Shift lines up the left edge of stacked displays");
        below.X = 292;
        Check(Layout.SnapToNeighbor(below, new[] { neighbor }, 20, true).Right == neighbor.Right, "Shift can also line up the right edge");
        Check(UiText.Get("LayoutHint").Contains("Shift") && UiText.Get("CalibrationHint").Contains("Shift"), "Shift snapping is explained in both modes");
        foreach (int size in new[] { 16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 96, 128 })
        using (Icon icon = AppIcons.Load(size))
            Check(icon.Size == new Size(size, size) && IsSkyIcon(icon), "embedded sky-blue image with transparent corners at " + size + " px");
        var primary = new Display { Primary = true, Pixels = new Rectangle(0, 0, 1920, 1080), Area = neighbor };
        var wide = new Display { Pixels = new Rectangle(-3840, 0, 3840, 1080), Area = new RectangleF(0, 0, 1200, 340) };
        var lower = new Display { Pixels = new Rectangle(-1080, 1080, 1080, 1920), Area = new RectangleF(0, 0, 340, 600) };
        Layout.Arrange(new[] { primary, wide, lower });
        Check(wide.Area.Top == primary.Area.Top && lower.Area.Top == wide.Area.Bottom,
            "arrangement prefers a shared edge over a closer diagonal corner");

        var left = new Display {
            Id = "left", Name = "Wide", Number = 1, Pixels = new Rectangle(-1920, -100, 1920, 1080),
            Area = new RectangleF(0, 0, 600, 340)
        };
        var right = new Display {
            Id = "right", Name = "Portrait", Number = 2, Pixels = new Rectangle(0, -540, 2160, 3840),
            Area = new RectangleF(600, 60, 340, 600)
        };
        var layout = new Layout(new[] { left, right });
        Point target;
        Check(layout.AllDisplaysReachable, "mixed orientation connected");
        Check(layout.Map(new Point(-1,440), new Point(0,440), true, out target) && target == new Point(0,165), "physical height preserved");
        Check(layout.Map(target, new Point(-1,target.Y), true, out target) && target == new Point(-1,440), "round trip with negative origin");
        Check(layout.Map(new Point(-1,0), new Point(4,0), true, out target) && target == new Point(-1,0), "closed edge");
        Check(!layout.Map(new Point(-2,440), new Point(-1,440), true, out target), "ordinary movement passes through");

        var cornerSource = new Display { Pixels = new Rectangle(0, 0, 100, 100), Area = new RectangleF(0, 0, 100, 100) };
        var adjacent = new Display { Pixels = new Rectangle(100, 0, 100, 100), Area = new RectangleF(100, 0, 100, 100) };
        var cornerLayout = new Layout(new[] { cornerSource, adjacent });
        Check(cornerLayout.Map(new Point(99, 99), new Point(100, 100), false, out target) && target == new Point(100, 99),
            "diagonal movement through the last pixel reaches the right display");
        adjacent.Pixels = new Rectangle(0, 100, 100, 100);
        adjacent.Area = new RectangleF(0, 100, 100, 100);
        cornerLayout = new Layout(new[] { cornerSource, adjacent });
        Check(cornerLayout.Map(new Point(99, 99), new Point(100, 100), false, out target) && target == new Point(99, 100),
            "diagonal movement can take the open bottom edge");
        var diagonal = new Display { Pixels = new Rectangle(100, 100, 100, 100), Area = new RectangleF(100, 100, 100, 100) };
        cornerLayout = new Layout(new[] { cornerSource, adjacent, diagonal });
        Check(cornerLayout.Map(new Point(99, 99), new Point(100, 100), true, out target) && target == new Point(99, 100),
            "a third monitor beyond the corner does not mask the open bottom edge");
        Check(cornerLayout.Map(new Point(98, 99), new Point(100, 100), true, out target) && target == new Point(99, 100),
            "diagonal motion into a third monitor preserves the first intersection with the bottom edge");

        right.Pixels = new Rectangle(0, 0, 1080, 600);
        layout = new Layout(new[] { left, right });
        Check(layout.Map(new Point(-10,900), new Point(0,599), true, out target) && target == new Point(0,254), "Windows corner snap does not change physical exit height");
        right.Pixels = new Rectangle(120, 0, 1080, 600);
        layout = new Layout(new[] { left, right });
        Check(layout.Map(new Point(-1,440), new Point(0,440), false, out target) && target == new Point(120,110), "physical seam crosses a gap in Windows coordinates");

        right.Pixels = new Rectangle(-400, -2260, 3840, 2160);
        right.Area = new RectangleF(120, -340, 600, 340);
        layout = new Layout(new[] { left, right });
        Check(layout.Map(new Point(-960,-100), new Point(-960,-101), true, out target) && target == new Point(753,-101), "physical horizontal position preserved");
        Check(layout.Map(target, new Point(target.X,-100), true, out target) && Math.Abs(target.X + 960) <= 1 && target.Y == -100, "vertical round trip");
        right.Area = new RectangleF(600, -340, 600, 340);
        Check(!new Layout(new[] { left, right }).AllDisplaysReachable, "corner is closed");
        right.Area = new RectangleF(599, 0, 600, 340);
        Check(new Layout(new[] { left, right }).AllDisplaysReachable, "facing edges still connect when their borders overlap");
        right.Area = new RectangleF(0, 25, 600, 340);
        left.Area = new RectangleF(0, 0, 600, 340);
        Check(new Layout(new[] { left, right }).Seams.Any(s => s.A.Id == left.Id && s.Edge == Side.Bottom), "overlapping displays with matching x positions keep a vertical route");
        right.Area = new RectangleF(610, 0, 600, 340);
        Check(new Layout(new[] { left, right }).AllDisplaysReachable, "facing edges still connect across a gap");
        var beyond = new Display { Id = "beyond", Area = new RectangleF(1300, 0, 600, 340) };
        layout = new Layout(new[] { left, right, beyond });
        Check(layout.AllDisplaysReachable && !layout.Seams.Any(s => s.A.Id == left.Id && s.B.Id == beyond.Id), "a farther display cannot displace an intervening display");

        var original = new RectangleF(20, 30, 600, 340);
        RectangleF resized = Layout.ResizeProportionally(original, new Point(0, -1), new PointF(20, 34), new PointF(0.5f, 1));
        Check(Math.Abs(resized.Width - 540) < 0.01f && Math.Abs(resized.Height - 306) < 0.01f && resized.Bottom == original.Bottom, "top edge shrinks both dimensions and anchors the bottom");
        resized = Layout.ResizeProportionally(original, new Point(1, 0), new PointF(120, 50), PointF.Empty);
        Check(Math.Abs(resized.Width - 720) < 0.01f && Math.Abs(resized.Height - 408) < 0.01f && resized.Location == original.Location, "right edge scales proportionally from the opposite corner");
        resized = Layout.ResizeProportionally(original, new Point(-1, -1), new PointF(-60, -34), new PointF(1, 1));
        Check(Math.Abs(resized.Width - 660) < 0.01f && Math.Abs(resized.Height - 374) < 0.01f && resized.Right == original.Right && resized.Bottom == original.Bottom, "corner drag scales from the opposite corner");
        Check(RulerOverlay.TickPosition(100, 1920, 600) == 320 && RulerOverlay.TickPosition(100, 1920, 480) == 400, "ruler spacing changes with physical size");

        Check(Layout.ConstrainPosition(new RectangleF(30001, -31000, 71, 133)) ==
            new RectangleF(30000, -30000, 71, 133), "editing keeps coordinates readable after a restart");
        var square = new RectangleF(0, 0, 71, 71);
        Check(Layout.ResizeProportionally(square, new Point(1, 0), new PointF(20000, 0), PointF.Empty).Width == 10000,
            "resize stops exactly at the largest loadable size");
        square.Size = new SizeF(133, 133);
        Check(Layout.ResizeProportionally(square, new Point(1, 0), new PointF(-200, 0), PointF.Empty).Width == 40,
            "resize stops exactly at the smallest loadable size");
        if (args.Length == 0) return;
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
#if STORE_BUILD
        CheckPausedStoreRestart();
#endif
        CheckStartupRegistration();
        CheckButtonPaint();
        if (InstanceWindow.Find() == IntPtr.Zero)
        using (var probe = new RestoreProbe())
        {
            Check(InstanceWindow.Find() == probe.Handle && InstanceWindow.RequestRestore(), "duplicate startup finds and notifies an existing hidden window");
            Application.DoEvents();
            Check(probe.Received, "the restore message reaches the first instance");
        }
        using (Icon published = Icon.ExtractAssociatedIcon(args[1]))
            Check(published != null && IsSkyIcon(published), "Windows extracts the sky-blue icon from the release executable");
        CheckResizeInteraction();
        CheckResizeGrip(643, 210, -60, 0, 540, 306, "right resize grip accepts pointer input outside the outline");
        CheckResizeGrip(340, 383, 0, -34, 540, 306, "bottom resize grip accepts pointer input outside the outline");
        CheckResizeGrip(644, 384, -60, -34, 540, 306, "bottom-right corner resizes both dimensions");
        CheckResizeRouting();
        CheckRoutingLifetime();
        var connected = CursorSeam.Windows.ReadDisplays();
        var desktop = new Layout(connected);
        foreach (Display display in connected)
            Console.WriteLine("Display " + display.Number + " " + display.Pixels + " " + display.Area + " estimated=" + display.Estimated);
        Check(connected.Count > 0, "native display enumeration");
        Rectangle clip;
        Check(GetClipCursor(out clip) && Rectangle.FromLTRB(clip.X, clip.Y, clip.Width, clip.Height) == desktop.Desktop, "native clip matches virtual desktop");

        CheckConnectedRulers();
        foreach (Display display in desktop.Displays)
        using (var ruler = new RulerOverlay(display, desktop.Seams))
        {
            IntPtr window = ruler.Handle;
            Rectangle bounds;
            Check(GetWindowRect(window, out bounds) && Rectangle.FromLTRB(bounds.X, bounds.Y, bounds.Width, bounds.Height) == display.Pixels, "ruler covers display " + display.Number);
            uint colorKey, flags;
            byte opacity;
            Check((GetWindowLong(window, -20) & 0x08080020) == 0x08080020 &&
                GetLayeredWindowAttributes(window, out colorKey, out opacity, out flags) && colorKey == 0xff00ff && (flags & 1) == 1,
                "ruler is transparent and does not take focus on display " + display.Number);
        }
        using (var ruler = new RulerOverlay(new Display { Pixels = new Rectangle(0, 0, 1000, 560),
            Area = new RectangleF(0, 0, 300, 168) }, new List<Seam>()))
        using (var bitmap = new Bitmap(1000, 560))
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(BoardStyle.Surface);
            ruler.DrawRulers(graphics, bitmap.Size);
            int inset = Math.Max(1, (int)Math.Round(graphics.DpiX / 96)) + 2;
            int accent = BoardStyle.RulerAccent.ToArgb();
            Check(bitmap.GetPixel(250, inset).ToArgb() == accent && bitmap.GetPixel(250, bitmap.Height - 1 - inset).ToArgb() == accent &&
                bitmap.GetPixel(inset, 150).ToArgb() == accent && bitmap.GetPixel(bitmap.Width - 1 - inset, 150).ToArgb() == accent, "ruler is drawn on all four edges");
        }

        using (var form = new Form())
        using (var router = new MouseRouter())
        {
            // Empty layout ensures input cannot be redirected while verifying registration.
            router.Start(new Layout(new Display[0]), form.Handle);
            Check(router.Active != null, "mouse hook and raw input registered");
            router.Stop();
        }
        CheckCorrectionControls(args[0]);
        CheckHiddenStartup();
        Check(true, "off-screen application render");
    }
}
