using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace CursorSeam
{
    internal sealed class AboutDialog : Form
    {
        const string ReviewUri = "ms-windows-store://review/?ProductId=9NFDPZ4LHD71";
        const string ReviewPage = "https://apps.microsoft.com/detail/9NFDPZ4LHD71";
        const string NewIssue = "https://github.com/nekomimiyks/CursorSeam/issues/new?title=";

        internal const string GithubProfile = "https://github.com/nekomimiyks";
        internal const string StoreApps = "https://apps.microsoft.com/search/publisher?name=nekomimiyks";
        internal const string StoreAppUri = "ms-windows-store://publisher/?name=nekomimiyks";
        private readonly LinkLabel github = MakeLink("GithubProfile"), store = MakeLink("StoreApps");
        private readonly Label error = new Label { AutoSize = true, Visible = false };
        private readonly Label versionLabel = new Label { AutoSize = true, Margin = new Padding(0, 7, 0, 18) };
        private readonly Button close = new Button
        {
            AutoSize = true, MinimumSize = new Size(102, 36), DialogResult = DialogResult.Cancel,
            Anchor = AnchorStyles.Right, Margin = new Padding(0, 17, 0, 0), UseVisualStyleBackColor = false
        };

        internal AboutDialog()
        {
            Text = UiText.Get("AboutApp");
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = MaximizeBox = false;

            var content = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 1,
                Padding = new Padding(24, 22, 21, 20), MinimumSize = new Size(208, 0) };
            var name = new Label { Text = UiText.Get("WindowTitle"), AutoSize = true, Margin = Padding.Empty };
#if STORE_BUILD
            string version = typeof(AboutDialog).Assembly.GetName().Version.ToString();
#else
            string version = Application.ProductVersion;
#endif
            versionLabel.Text = UiText.Format("AppVersion", version);
            var rows = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Top, Margin = Padding.Empty };
            rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            rows.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            versionLabel.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            versionLabel.Margin = new Padding(24, 0, 0, 12);
            rows.Controls.Add(name);
            rows.Controls.Add(versionLabel);
            AddDivider(rows);
            var heading = new Label { AutoSize = true, Text = UiText.Get("Feedback"), Margin = new Padding(0, 0, 0, 12) };
            rows.Controls.Add(heading);
            rows.SetColumnSpan(heading, 2);
            AddFeedback(rows, "RateApp", "Microsoft Store", ReviewUri);
            AddFeedback(rows, "RequestFeature", "GitHub", NewIssue + "%5BFeature%5D%20");
            AddFeedback(rows, "ReportBug", "GitHub", NewIssue + "%5BBug%5D%20");
            AddDivider(rows);
            content.Controls.Add(rows);
            github.LinkClicked += (sender, e) => ShowLinkResult(TryOpen(GithubProfile));
            store.LinkClicked += (sender, e) => ShowLinkResult(OpenStore(TryOpen));
            github.Margin = new Padding(0, 0, 0, 9);
            store.Margin = new Padding(0);
            var publishers = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            github.Margin = new Padding(0, 0, 16, 0);
            store.Margin = Padding.Empty;
            publishers.Controls.Add(github);
            publishers.Controls.Add(store);
            content.Controls.Add(publishers);
            content.Controls.Add(error);
            close.Text = UiText.Get("CloseAbout");
            content.Controls.Add(close);
            Controls.Add(content);
            CancelButton = close;
            ActiveControl = close;
            ApplyTheme();
        }

        static void AddDivider(TableLayoutPanel rows)
        {
            var divider = new Panel { Height = 1, BackColor = BoardStyle.FieldBorder, Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, 12) };
            rows.Controls.Add(divider);
            rows.SetColumnSpan(divider, 2);
        }

        readonly System.Collections.Generic.List<LinkLabel> feedbackLinks = new System.Collections.Generic.List<LinkLabel>();
        readonly System.Collections.Generic.List<Label> destinations = new System.Collections.Generic.List<Label>();

        void AddFeedback(TableLayoutPanel rows, string caption, string destination, string url)
        {
            var link = MakeLink(caption);
            link.Margin = new Padding(0, 0, 28, 12);
            var target = new Label { AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Text = destination + " ↗", Margin = Padding.Empty, Cursor = Cursors.Hand, ForeColor = BoardStyle.Muted };
            target.Click += delegate { ((IButtonControl)link).PerformClick(); };
            link.LinkClicked += delegate { ShowLinkResult(TryOpen(url) || (url == ReviewUri && TryOpen(ReviewPage))); };
            feedbackLinks.Add(link);
            destinations.Add(target);
            rows.Controls.Add(link);
            rows.Controls.Add(target);
        }

        internal static LinkLabel MakeLink(string key)
        {
            var link = new LinkLabel { AutoSize = true, TabStop = true, Text = UiText.Get(key), LinkBehavior = LinkBehavior.HoverUnderline, UseMnemonic = false };
            StyleLink(link);
            return link;
        }

        internal static void StyleLink(LinkLabel link, bool prominent = false)
        {
            link.LinkColor = BoardStyle.HighContrast ? SystemColors.HotTrack :
                (prominent ? BoardStyle.Accent : BoardStyle.Muted);
            link.ActiveLinkColor = BoardStyle.HighContrast ? SystemColors.HotTrack : BoardStyle.Accent;
            link.VisitedLinkColor = link.LinkColor;
        }

        internal static bool OpenStore(Func<string, bool> tryOpen)
        {
            return tryOpen(StoreAppUri) || tryOpen(StoreApps);
        }

        private static bool TryOpen(string url)
        {
            try
            {
                using (var browser = Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })) { }
                return true;
            }
            catch (Win32Exception) { return false; }
        }

        private void ShowLinkResult(bool opened)
        {
            if (!opened) error.Text = UiText.Get("AboutLinkError");
            error.Visible = !opened;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            BoardStyle.ApplyTitleBar(Handle);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (!BoardStyle.IsThemeChange(m.Msg)) return;
            BoardStyle.RefreshTheme();
            ApplyTheme();
            BoardStyle.ApplyTitleBar(Handle);
        }

        private void ApplyTheme()
        {
            BackColor = BoardStyle.Surface;
            ForeColor = BoardStyle.Ink;
            versionLabel.ForeColor = BoardStyle.Muted;
            foreach (var link in feedbackLinks) StyleLink(link, true);
            foreach (var label in destinations) label.ForeColor = BoardStyle.Muted;
            StyleLink(github, true);
            StyleLink(store, true);
            close.FlatStyle = BoardStyle.HighContrast ? FlatStyle.System : FlatStyle.Flat;
            close.BackColor = BoardStyle.Field;
            close.ForeColor = BoardStyle.Ink;
            close.FlatAppearance.BorderColor = BoardStyle.FieldBorder;
            close.FlatAppearance.MouseOverBackColor = BoardStyle.QuietButton;
        }
    }
}
