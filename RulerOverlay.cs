using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace CursorSeam
{
    internal sealed class RulerOverlay : Form
    {
        private struct Segment
        {
            internal Side Edge;
            internal int Start, End;
        }

        private SizeF millimeters;
        private List<Segment> segments = new List<Segment>();

        internal RulerOverlay(Display display, List<Seam> seams)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = TransparencyKey = Color.Magenta;
            DoubleBuffered = true;
            Bounds = display.Pixels;
            UpdateDisplay(display, seams);
        }

        internal void UpdateDisplay(Display current, List<Seam> seams)
        {
            // A moving neighbor changes this ruler even when this display stays still.
            var next = new List<Segment>();
            foreach (Seam seam in seams)
            {
                if (seam.A != current) continue;
                float origin = seam.Vertical ? current.Area.Top : current.Area.Left;
                double scale = seam.Vertical ? current.Pixels.Height / (double)current.Area.Height
                                             : current.Pixels.Width / (double)current.Area.Width;
                // Map [From, To) to the pixel centers used by Layout.Map.
                int start = (int)Math.Ceiling((seam.From - origin) * scale - 0.5);
                int end = (int)Math.Ceiling((seam.To - origin) * scale - 0.5);
                if (start < end) next.Add(new Segment { Edge = seam.Edge, Start = start, End = end });
            }
            if (millimeters == current.Area.Size && segments.SequenceEqual(next)) return;
            millimeters = current.Area.Size;
            segments = next;
            Invalidate();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                // Layered, mouse-transparent, non-activating, and hidden from Alt+Tab.
                parameters.ExStyle |= 0x00080000 | 0x00000020 | 0x08000000 | 0x00000080;
                return parameters;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            DrawRulers(e.Graphics, ClientSize);
        }

        internal static float TickPosition(int millimeters, int pixels, float totalMillimeters)
        {
            return millimeters * pixels / totalMillimeters;
        }

        internal void DrawRulers(Graphics graphics, Size pixels)
        {
            if (pixels.Width < 60 || pixels.Height < 60 || millimeters.IsEmpty) return;
            int stroke = Math.Max(1, (int)Math.Round(graphics.DpiX / 96));
            int inset = stroke + 2;
            using (var shadow = new Pen(Color.FromArgb(20, 27, 36), stroke + 2))
            using (var line = new Pen(BoardStyle.RulerAccent, stroke))
            using (var highlight = new Pen(BoardStyle.RulerSeam, stroke))
            using (var font = BoardStyle.CreateFont(10f * stroke, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                DrawAxis(graphics, true, pixels.Width, pixels.Height, millimeters.Width, inset, shadow, line, highlight, font);
                DrawAxis(graphics, false, pixels.Height, pixels.Width, millimeters.Height, inset, shadow, line, highlight, font);
            }
        }

        private bool IsConnected(Side edge, int pixel)
        {
            foreach (Segment segment in segments)
                if (segment.Edge == edge && segment.Start <= pixel && pixel < segment.End) return true;
            return false;
        }

        private void DrawAxis(Graphics graphics, bool horizontal, int length, int breadth, float millimeters,
                              int inset, Pen shadow, Pen line, Pen highlight, Font font)
        {
            int near = inset, far = breadth - 1 - inset;
            Side nearSide = horizontal ? Side.Top : Side.Left;
            Side farSide = horizontal ? Side.Bottom : Side.Right;
            DrawLine(graphics, horizontal, shadow, inset, near, length - 1 - inset, near);
            DrawLine(graphics, horizontal, shadow, inset, far, length - 1 - inset, far);
            DrawLine(graphics, horizontal, line, inset, near, length - 1 - inset, near);
            DrawLine(graphics, horizontal, line, inset, far, length - 1 - inset, far);
            float pixelsPerMillimeter = length / millimeters;
            int stroke = (int)line.Width;
            int step = pixelsPerMillimeter >= 2 ? 1 : pixelsPerMillimeter >= 0.4f ? 5 : 10;
            int labelStep = pixelsPerMillimeter >= 1.3f ? 50 : pixelsPerMillimeter >= 0.65f ? 100 : 200;
            for (int mm = step; mm < millimeters; mm += step)
            {
                int along = (int)Math.Round(TickPosition(mm, length, millimeters));
                if (along < inset * 2 || along >= length - inset * 2) continue;
                int tick = (mm % 10 == 0 ? 13 : mm % 5 == 0 ? 8 : 4) * stroke;
                DrawLine(graphics, horizontal, shadow, along, near, along, near + tick);
                DrawLine(graphics, horizontal, shadow, along, far, along, far - tick);
                Pen nearPen = IsConnected(nearSide, along) ? highlight : line;
                Pen farPen = IsConnected(farSide, along) ? highlight : line;
                DrawLine(graphics, horizontal, nearPen, along, near, along, near + tick);
                DrawLine(graphics, horizontal, farPen, along, far, along, far - tick);
                if (mm % labelStep != 0 || along < 35 || along >= length - 35) continue;
                string text = UiText.Format("RulerCentimeters", mm / 10);
                int gap = tick + 4;
                Size size = TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.NoPadding);
                DrawLabel(graphics, horizontal, text, font, size, along, near + gap, false, nearPen.Color);
                DrawLabel(graphics, horizontal, text, font, size, along, far - gap, true, farPen.Color);
            }
            // Keep the highlighted section continuous across the shadows of the ticks.
            foreach (Segment segment in segments)
            {
                if (segment.Edge != nearSide && segment.Edge != farSide) continue;
                int across = segment.Edge == nearSide ? near : far;
                int start = Math.Max(inset, segment.Start), end = Math.Min(length - 1 - inset, segment.End - 1);
                if (start <= end) DrawLine(graphics, horizontal, highlight, start, across, end, across);
            }
        }

        private static void DrawLine(Graphics graphics, bool horizontal, Pen pen, int a, int b, int c, int d)
        {
            if (horizontal) graphics.DrawLine(pen, a, b, c, d);
            else graphics.DrawLine(pen, b, a, d, c);
        }

        private static void DrawLabel(Graphics graphics, bool horizontal, string text, Font font, Size size, int along, int across, bool far, Color color)
        {
            Point position = horizontal ? new Point(along - size.Width / 2, across - (far ? size.Height : 0))
                                        : new Point(across - (far ? size.Width : 0), along - size.Height / 2);
            TextRenderer.DrawText(graphics, text, font, position, color, Color.FromArgb(20, 27, 36), TextFormatFlags.NoPadding);
        }
    }
}
