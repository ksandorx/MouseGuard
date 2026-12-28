using System;
using System.Drawing;
using System.Windows.Forms;

namespace MouseGuard
{
    internal sealed class Dashboard : Form
    {
        private readonly Tray app;
        private readonly float scale;
        private readonly Color ink = Color.FromArgb(22, 43, 53), muted = Color.FromArgb(74, 96, 106),
            green = Color.FromArgb(0, 112, 71), pale = Color.FromArgb(241, 247, 246);
        private readonly Label heading, bounds, releases, moves, disconnects, last, signal, help;
        private readonly PictureBox image;
        private readonly Button toggle, release;
        private readonly ComboBox language;
        private readonly Label languageTitle, footer;
        private readonly Label[] captions = new Label[3];
        private readonly CheckBox startup, assist;
        private State shown = (State)(-1);
        private bool updating;
        private int S(int n) { return (int)Math.Round(n * scale); }
        private T Place<T>(T c, int x, int y, int w, int h) where T : Control
        {
            c.SetBounds(S(x), S(y), S(w), S(h));
            Controls.Add(c); return c;
        }
        private Label TextAt(string value, int x, int y, int w, int h, int font, Color color, bool bold)
        {
            Label l = new Label();
            l.AutoSize = false; l.UseMnemonic = false; l.TextAlign = ContentAlignment.MiddleLeft;
            l.Text = value; l.ForeColor = color;
            l.Font = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", S(font), FontStyle.Regular, GraphicsUnit.Pixel);
            return Place(l, x, y, w, h);
        }
        private Label Metric(Panel band, int index, int x, int width)
        {
            Label value = TextAt("0", x, 13, width, 36, 27, ink, true);
            Label label = captions[index] = TextAt("", x, 49, width, 25, 13, muted, false);
            band.Controls.Add(value);
            band.Controls.Add(label);
            return value;
        }
        private Button ActionButton(string caption, int x, int width, bool primary)
        {
            Button b = new Button();
            b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = primary ? 0 : 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(185, 204, 201);
            b.BackColor = primary ? green : Color.White; b.ForeColor = primary ? Color.White : ink;
            b.Text = caption; b.Cursor = Cursors.Hand;
            return Place(b, x, 467, width, 42);
        }
        internal Dashboard(Tray app, Icon icon)
        {
            this.app = app;
            AutoScaleMode = AutoScaleMode.None;
            using (Graphics g = CreateGraphics()) scale = g.DpiX / 96f;
            Font = new Font("Segoe UI", S(14), FontStyle.Regular, GraphicsUnit.Pixel);
            StartPosition = FormStartPosition.CenterScreen;
            Text = Words.Title; Icon = icon;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
            ClientSize = new Size(S(476), S(552));
            BackColor = Color.White; ForeColor = ink; DoubleBuffered = true;
            image = Place(new PictureBox(), 24, 21, 46, 46);
            heading = TextAt("", 82, 13, 374, 35, 22, ink, true);
            bounds = TextAt("", 83, 47, 375, 24, 13, muted, false);
            Panel band = Place(new Panel(), 0, 88, 476, 90);
            band.BackColor = pale;
            releases = Metric(band, 0, 24, 154);
            moves = Metric(band, 1, 183, 142);
            disconnects = Metric(band, 2, 331, 139);

            signal = TextAt("", 23, 194, 433, 25, 15, ink, true);
            help = TextAt("", 23, 221, 430, 47, 14, muted, false);
            last = TextAt("", 23, 275, 439, 25, 13, muted, false);
            TextAt("", 24, 313, 428, 1, 12, muted, false).BackColor = Color.FromArgb(220, 230, 229);
            assist = Place(new CheckBox(), 26, 329, 426, 32);
            assist.Text = Words.AssistDetails;
            startup = Place(new CheckBox(), 26, 365, 426, 32);
            startup.Text = Words.Startup;
            languageTitle = TextAt("", 23, 405, 179, 30, 14, ink, false);
            language = Place(new ComboBox(), 214, 406, 238, 30);
            language.DropDownStyle = ComboBoxStyle.DropDownList;
            language.SelectionChangeCommitted += delegate
            {
                int choice = language.SelectedIndex;
                BeginInvoke(new Action(delegate { if (!IsDisposed) app.SetLanguage(choice); }));
            };
            SyncSettings();
            assist.CheckedChanged += delegate { if (!updating) app.SetAssist(assist.Checked); };
            startup.CheckedChanged += delegate { if (!updating) app.SetStartup(startup.Checked); };
            release = ActionButton("", 24, 290, true);
            release.Click += delegate { app.Rescue(false); };
            toggle = ActionButton(Words.Pause, 324, 128, false);
            toggle.Click += delegate { app.Toggle(); };
            footer = TextAt(Words.Footer, 23, 515, 435, 28, 13, muted, false);
            KeyPreview = true;
            KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); };
            FormClosed += delegate { if (image.Image != null) image.Image.Dispose(); };
            ApplyLanguage();
        }
        internal void ApplyLanguage()
        {
            Text = Words.Title;
            captions[0].Text = Words.Releases;
            captions[1].Text = Words.Moves;
            captions[2].Text = Words.Disconnects;
            assist.Text = Words.AssistDetails;
            startup.Text = Words.Startup;
            languageTitle.Text = Words.Language;
            language.AccessibleName = Words.Language;
            language.BeginUpdate();
            language.Items.Clear();
            language.Items.AddRange(Words.Names);
            language.SelectedIndex = Words.Choice;
            language.EndUpdate();
            string key = app.Receiver.Shortcut;
            release.Text = Words.Release + (key == null ? "" : "    " + key);
            footer.Text = Words.Footer;
            RefreshData();
        }
        internal void SyncSettings()
        {
            updating = true;
            assist.Checked = app.Service.Assist; startup.Checked = Settings.Startup;
            updating = false;
        }
        internal void RefreshData()
        {
            Service v = app.Service;
            if (shown != app.Status)
            {
                shown = app.Status;
                Image old = image.Image;
                image.Image = Badge.Paint(image.Width, shown);
                if (old != null) old.Dispose();
                heading.ForeColor = shown == State.On ? green : shown == State.Paused ? ink : Color.FromArgb(160, 83, 0);
            }
            heading.Text = app.Headline;
            string desktop = v.Desktop.IsEmpty ? "" : v.Desktop.Width + " × " + v.Desktop.Height + "    ·    ";
            bounds.Text = desktop + (v.Paused ? Words.Disabled : !v.Available ? Words.Idle :
                v.Limited ? Words.Restricted : Words.Free) + "    ·    " + Words.Since + " " + v.Started.ToString("HH:mm");
            releases.Text = v.Freed.ToString(); moves.Text = v.Helps.ToString();
            disconnects.Text = v.Removals.ToString();
            last.Text = v.Last;
            toggle.Text = v.Paused ? Words.Resume : Words.Pause;
            long age = v.Clock.ElapsedMilliseconds - v.LastInput;
            signal.Text = v.Paused ? Words.AssistOff :
                !app.Receiver.Listening ? Words.NoSignal :
                v.LastInput < 0 ? Words.Test :
                age < 600 ? Words.Signal :
                age < 60000 ? string.Format(Words.Seconds, Math.Max(1, age / 1000)) :
                string.Format(Words.Minutes, age / 60000);
            help.Text = v.Paused ? Words.ManualHelp :
                v.Suspended && v.Limited ? Words.CaptureHelp :
                !app.Receiver.Listening ? Words.BasicHelp :
                Words.SignalHelp;
        }
    }
}
