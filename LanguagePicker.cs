using System;
using System.Drawing;
using System.Windows.Forms;

namespace MouseGuard
{
    internal sealed class LanguagePicker : Form
    {
        private readonly TextBox search = new TextBox();
        private readonly ListBox list = new ListBox();
        private readonly Label example = new Label(), count = new Label();
        private readonly Button apply = new Button();
        private readonly float scale;
        internal int Selected { get; private set; }

        private int S(int n) { return (int)Math.Round(n * scale); }
        private void Place(Control c, int x, int y, int w, int h)
        {
            c.SetBounds(S(x), S(y), S(w), S(h));
            Controls.Add(c);
        }
        private Button ActionButton(string caption, int x, int y, int width, EventHandler action)
        {
            var b = new Button();
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Color.FromArgb(176, 199, 193);
            b.Text = caption; b.Cursor = Cursors.Hand;
            b.Click += action;
            Place(b, x, y, width, 35);
            return b;
        }
        internal LanguagePicker(Icon icon)
        {
            AutoScaleMode = AutoScaleMode.None;
            using (Graphics g = CreateGraphics()) scale = g.DpiX / 96f;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(S(446), S(495));
            Text = "MouseGuard  ·  " + Words.Language;
            BackColor = Color.White;
            ForeColor = Color.FromArgb(22, 43, 53);
            Icon = icon;
            Font = new Font("Segoe UI", S(14), FontStyle.Regular, GraphicsUnit.Pixel);
            var heading = new Label();
            heading.Text = Words.Language + (Words.Language == "Language" ? "" : "   /   Language");
            heading.Font = new Font("Segoe UI Semibold", S(18), FontStyle.Regular, GraphicsUnit.Pixel);
            Place(heading, 17, 15, 320, 30);
            count.TextAlign = ContentAlignment.MiddleRight;
            count.ForeColor = Color.FromArgb(0, 112, 71);
            Place(count, 342, 12, 85, 30);
            search.AccessibleName = Words.Language;
            search.Font = new Font("Segoe UI", S(16), FontStyle.Regular, GraphicsUnit.Pixel);
            Place(search, 20, 52, 406, 31);
            list.IntegralHeight = false;
            list.BorderStyle = BorderStyle.FixedSingle;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = S(30);
            list.AccessibleName = Words.Language;
            list.DrawItem += DrawRow;
            Place(list, 20, 90, 406, 215);
            example.BackColor = Color.FromArgb(241, 247, 246);
            example.TextAlign = ContentAlignment.MiddleCenter;
            Place(example, 20, 313, 406, 58);
            ActionButton("↺  Windows", 20, 382, 127, delegate { Finish("auto"); });
            ActionButton("⚓  Pirate", 158, 382, 128, delegate { PreviewMode("pirate"); });
            ActionButton("☺  Emoji", 297, 382, 129, delegate { PreviewMode("emoji"); });
            CancelButton = ActionButton("Esc", 20, 440, 127, delegate { DialogResult = DialogResult.Cancel; });
            apply.Text = "✓   OK";
            apply.BackColor = Color.FromArgb(0, 112, 71);
            apply.ForeColor = Color.White; apply.FlatStyle = FlatStyle.Flat;
            apply.FlatAppearance.BorderSize = 0;
            apply.Cursor = Cursors.Hand;
            apply.Click += delegate { Confirm(); };
            Place(apply, 158, 440, 268, 35);
            AcceptButton = apply;
            search.TextChanged += delegate { Filter(); };
            search.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Down && e.KeyCode != Keys.Up) return;
                e.SuppressKeyPress = true;
                if (list.Items.Count > 0) list.SelectedIndex = Math.Min(list.Items.Count - 1,
                    Math.Max(0, list.SelectedIndex + (e.KeyCode == Keys.Down ? 1 : -1)));
            };
            list.SelectedIndexChanged += delegate { UpdateExample(); };
            list.MouseDoubleClick += delegate(object sender, MouseEventArgs e)
            {
                if (list.IndexFromPoint(e.Location) >= 0) Confirm();
            };
            Filter();
            Shown += delegate { search.Focus(); };
        }
        private void DrawRow(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= list.Items.Count) return;
            Translation t = (Translation)list.Items[e.Index];
            bool current = (e.State & DrawItemState.Selected) != 0;
            Color color = current ? Color.White : ForeColor;
            using (Brush brush = new SolidBrush(current ? Color.FromArgb(0, 112, 71) : Color.White))
                e.Graphics.FillRectangle(brush, e.Bounds);
            var bounds = e.Bounds;
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            bounds.X += S(7); bounds.Width = S(167);
            TextRenderer.DrawText(e.Graphics, t.Native, Font, bounds, color, flags |
                (t.Rtl ? TextFormatFlags.RightToLeft : TextFormatFlags.Default));
            bounds.X = S(183); bounds.Width = e.Bounds.Width - S(189);
            TextRenderer.DrawText(e.Graphics, t.English + "   ·   " + t.Code, Font, bounds,
                current ? Color.White : Color.FromArgb(76,99,108), flags);
            e.DrawFocusRectangle();
        }
        private void PreviewMode(string code)
        {
            search.Clear();
            list.SelectedItem = Words.All[code];
            list.Focus();
        }
        private void Filter()
        {
            list.BeginUpdate();
            list.Items.Clear();
            foreach (var t in Words.Find(search.Text)) list.Items.Add(t);
            if (search.Text.Trim().Length == 0) list.SelectedItem = Words.Current;
            else if (list.Items.Count > 0) list.SelectedIndex = 0;
            list.EndUpdate();
            count.Text = list.Items.Count + " / " + Words.All.Count;
            UpdateExample();
        }
        private void UpdateExample()
        {
            var t = list.SelectedItem as Translation;
            apply.Enabled = t != null;
            example.RightToLeft = t != null && t.Rtl ? RightToLeft.Yes : RightToLeft.No;
            example.Text = t == null ? "—" : t.Text["Active"] + Environment.NewLine + t.Text["Release"];
        }
        private void Confirm()
        {
            var t = list.SelectedItem as Translation;
            if (t != null) Finish(t.Code);
        }
        private void Finish(string code)
        {
            Selected = Array.IndexOf(Words.Codes, code);
            DialogResult = DialogResult.OK;
        }
    }
}
