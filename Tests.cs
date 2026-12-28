using System;
using System.Drawing;
using System.Windows.Forms;

namespace MouseGuard
{
    internal static class Tests
    {
        private static int total;
        private static void Check(bool success, string name)
        {
            if (!success) throw new Exception("FAIL: " + name);
            total++;
            Console.WriteLine("OK  " + name);
        }
        private static Frame Normal()
        {
            Frame f = new Frame();
            f.Screen = f.Desktop = f.Clip = new Rectangle(0,0,1920,1080);
            f.Window = new IntPtr(10);
            f.Point = new Point(700,300);
            return f;
        }
        private static Frame Limited()
        {
            Frame f = Normal();
            f.Clip = new Rectangle(160,160,541,480);
            return f;
        }
        private static Input Input(int x, int y)
        {
            return new Input { X = x, Y = y, Count = 5 };
        }
        private static bool None(ActionPlan p) { return !p.Release && p.Move.IsEmpty; }
        private static ActionPlan Last(Frame f, Input data, bool assist)
        {
            Guard g = new Guard();
            for (int i=0;i<3;i++)
                if (!None(g.Evaluate(f, data, i*40, assist))) throw new Exception("premature intervention");
            return g.Evaluate(f, data, 120, assist);
        }
        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                if (args.Length >= 1 && args[0] == "--preview")
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Words.Select(args.Length == 2 ? Array.IndexOf(Words.Codes, args[1]) : Array.IndexOf(Words.Codes, "en"), false);
                    using (Tray tray = new Tray())
                    {
                        tray.Service.Desktop = Normal().Desktop;
                        tray.Service.Available = true;
                        using (Icon icon = Badge.Create(State.On))
                        using (Dashboard window = new Dashboard(tray, icon))
                        using (LanguagePicker picker = new LanguagePicker(icon))
                        using (Panel surface = new Panel())
                        // Render the status summary above the settings divider for the README.
                        using (Bitmap b = new Bitmap(window.ClientSize.Width, window.ClientSize.Height * 313 / 552))
                        {
                            surface.Size = window.ClientSize;
                            surface.Font = window.Font;
                            surface.BackColor = window.BackColor;
                            surface.ForeColor = window.ForeColor;
                            int savedChoice = Words.Choice;
                            TextBox search = null;
                            ListBox choices = null;
                            foreach (Control control in picker.Controls)
                            {
                                if (control is TextBox) search = (TextBox)control;
                                if (control is ListBox) choices = (ListBox)control;
                            }
                            search.Text = "zzzzzz";
                            Check(choices.Items.Count == 0 && !((Button)picker.AcceptButton).Enabled, "empty search disables OK");
                            search.Text = "";
                            Check(choices.Items.Count == 103, "clear search");
                            for (int j = 0; j < Words.Codes.Length; j++)
                            {
                                Words.Select(j, false);
                                window.ApplyLanguage();
                                Check(window.Text == Words.Title && window.CurrentLanguage.Contains(Words.Name)
                                    && window.RightToLeftLayout == Words.Rtl, "live switch " + Words.Codes[j]);
                                if (j == 0) continue;
                                search.Text = Words.Codes[j];
                                Check(choices.SelectedItem == Words.All[Words.Codes[j]] && ((Button)picker.AcceptButton).Enabled,
                                    "select by code " + Words.Codes[j]);
                            }
                            Words.Select(savedChoice, false);
                            window.ApplyLanguage();
                            search.Text = "";
                            Check(choices.SelectedItem == Words.Current, "current language after clearing search");
                            System.IO.Directory.CreateDirectory("obj");
                            using (var panel = new Panel())
                            using (var picture = new Bitmap(picker.ClientSize.Width, picker.ClientSize.Height))
                            {
                                panel.Size = picker.ClientSize;
                                panel.Font = picker.Font;
                                panel.ForeColor = picker.ForeColor;
                                panel.BackColor = picker.BackColor;
                                Button accept = (Button)picker.AcceptButton, cancel = (Button)picker.CancelButton;
                                while (picker.Controls.Count != 0) panel.Controls.Add(picker.Controls[0]);
                                panel.CreateControl();
                                choices.SelectedItem = Words.Current;
                                panel.DrawToBitmap(picture, panel.ClientRectangle);
                                picture.Save("obj/picker.png", System.Drawing.Imaging.ImageFormat.Png);
                                foreach (Control c in panel.Controls)
                                {
                                    Button button = c as Button;
                                    if (button == null) continue;
                                    if (button.Text.Contains("Pirate") || button.Text.Contains("Emoji"))
                                    {
                                        string code = button.Text.Contains("Pirate") ? "pirate" : "emoji";
                                        button.PerformClick();
                                        Check(choices.SelectedItem == Words.All[code], "preview " + code);
                                        accept.PerformClick();
                                        Check(picker.DialogResult == DialogResult.OK && Words.Codes[picker.Selected] == code,
                                            "confirm " + code);
                                        picker.DialogResult = DialogResult.None;
                                    }
                                    if (button.Text.Contains("Windows"))
                                    {
                                        button.PerformClick();
                                        Check(picker.DialogResult == DialogResult.OK && picker.Selected == 0, "return to Windows");
                                        picker.DialogResult = DialogResult.None;
                                    }
                                }
                                cancel.PerformClick();
                                Check(picker.DialogResult == DialogResult.Cancel && Words.Choice == savedChoice, "cancel without saving");
                            }
                            surface.RightToLeft = window.RightToLeft;
                            while (window.Controls.Count != 0) surface.Controls.Add(window.Controls[0]);
                            surface.CreateControl();
                            using (var full = new Bitmap(surface.Width, surface.Height))
                            {
                                surface.DrawToBitmap(full, surface.ClientRectangle);
                                full.Save("obj/dashboard.png", System.Drawing.Imaging.ImageFormat.Png);
                            }
                            surface.DrawToBitmap(b, new Rectangle(0,0,b.Width,b.Height));
                            b.Save("preview.png", System.Drawing.Imaging.ImageFormat.Png);
                        }
                        tray.ExitThread();
                    }
                    return 0;
                }
                Check(Words.Resolve("auto","ru") == "ru" && Words.Resolve("auto","es") == "es", "match Windows UI language");
                Check(Words.Resolve("auto","zz") == "en" && Words.Resolve("invalid","ru") == "en", "English fallback");
                Check(Words.Resolve("es","ru") == "es", "manual language overrides Windows");
                Check(Words.Resolve("auto","de-AT") == "de" && Words.Resolve("auto","sah_RU") == "sah"
                    && Words.Resolve("auto","nb-NO") == "no" && Words.Resolve("auto","tl-PH") == "fil", "Windows locale variants");
                Check(Words.Resolve("auto","emoji") == "en" && Words.Resolve("pirate","en") == "pirate", "bonus modes require a choice");
                Check(Words.Find("якутский")[0].Code == "sah" && Words.Find("Саха тыла")[0].Code == "sah"
                    && Words.Find("SAH")[0].Code == "sah" && Words.Find(" espanol ")[0].Code == "es", "localized and accent-free search");
                int bonus = 0, rtl = 0;
                foreach (Translation t in Words.All.Values)
                {
                    if (t.Bonus) bonus++;
                    if (t.Rtl) rtl++;
                    Check(t.Text.Count == 53 && Words.Find(t.Native)[0] == t && Words.Find(t.English)[0] == t
                        && Words.Find(t.Text["Russian"]).Contains(t), "complete and searchable " + t.Code);
                }
                Check(Words.All.Count == 103 && bonus == 2 && rtl == 4, "101 languages, two bonus modes, four RTL layouts");
                Service translated = new Service();
                translated.Record(() => Words.AutoFreed);
                for (int i = 1; i < Words.Codes.Length; i++)
                {
                    Words.Select(i, false);
                    bool all = true;
                    foreach (var prop in typeof(Words).GetProperties(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static))
                    {
                        if (prop.PropertyType == typeof(string))
                            all &= !string.IsNullOrWhiteSpace((string)prop.GetValue(null, null));
                    }
                    Check(all && Words.All.Count + 1 == Words.Codes.Length, "all captions " + Words.Codes[i]);
                    Check(translated.Last.EndsWith(Words.AutoFreed) && string.Format(Words.Seconds, 37).Contains("37")
                        && string.Format(Words.Minutes, 42).Contains("42"), "changing language updates events and times " + Words.Codes[i]);
                    Check((Words.Title + " · " + Words.Captured).Length <= 63, "tray tooltip length " + Words.Codes[i]);
                }
                Check(typeof(Tray).Assembly.GetManifestResourceInfo("LICENSE") != null, "license embedded");
                Frame normal = Normal(), restricted = Limited();
                Input quiet = new Input(), right = Input(12,0);
                Check(None(Last(normal, quiet, true)), "idle mouse");
                Check(Last(restricted, quiet, true).Release, "persistent restriction");
                Check(Last(restricted, quiet, false).Release, "release independent of assist");
                Frame f = restricted;
                f.Suspended = true;
                Check(None(Last(f, right, true)), "drag, capture, hidden cursor or full screen");
                f.Suspended = false; f.Window = IntPtr.Zero;
                Check(None(Last(f, right, true)), "no foreground window");
                Guard guard = new Guard();
                guard.Evaluate(restricted, quiet, 0, true);
                Check(None(guard.Evaluate(normal, right, 100, true)), "transient restriction cleared itself");
                guard.Evaluate(restricted, quiet, 120, true);
                f = restricted; f.Window = new IntPtr(55);
                Check(None(guard.Evaluate(f, right, 220, true)), "foreground changed");
                guard.Reset();
                Check(None(guard.Evaluate(f, right, 320, true)), "pause and resume discard state");
                Check(None(guard.Evaluate(f, right, 3000, true)), "sleep or timer delay discards state");
                Check(guard.Evaluate(f, right, 3100, true).Release &&
                    None(guard.Evaluate(f, right, 3200, true)), "repeated clipping is rate-limited");
                f = normal; f.Desktop = new Rectangle(-1920,-120,3840,1200); f.Clip = f.Desktop;
                Check(None(Last(f, quiet, true)), "negative desktop origin");
                f.Clip = normal.Screen;
                Check(Last(f, quiet, true).Release, "clipped to a single display");
                f = normal; f.Clip = new Rectangle(0,0,1536,864);
                Check(Last(f, quiet, true).Release, "partial 125 percent DPI rectangle");
                f.Clip = new Rectangle(-100,-100,2300,1600);
                Check(None(Last(f, quiet, true)), "larger than desktop is unrestricted");
                Check(Last(normal, right, true).Move == new Point(12,0), "horizontal stall");
                Check(Last(normal, Input(0,-10), true).Move == new Point(0,-10), "vertical stall");
                Check(Last(normal, Input(35,-90), true).Move == new Point(12,-12), "bounded diagonal correction");
                Check(None(Last(normal, right, false)), "assist off");
                Check(None(Last(normal, Input(1,1), true)), "minor sensor noise");
                Check(None(Last(normal, new Input { X=200, Count=1 }, true)), "too few reports");
                f = normal; f.Point.X = 1919;
                Check(None(Last(f, right, true)), "real right edge");
                f.Point.X = 0;
                Check(None(Last(f, Input(-100,0), true)), "real left edge");
                f.Point.Y = 1079;
                Check(None(Last(f, Input(-100,120), true)), "real bottom corner");
                f.Point.Y = 0;
                Check(None(Last(f, Input(0,-10), true)), "real top edge");
                f.Point = new Point(1913,350);
                Check(Last(f, right, true).Move.X == 6, "stay inside current monitor");
                f = normal; f.Screen = f.Desktop = f.Clip = new Rectangle(-1920,0,1920,1080);
                f.Point.X = -900;
                Check(Last(f, Input(-15,0), true).Move.X == -12, "second display with negative X");
                f = normal; guard = new Guard(); bool ok = true;
                for (int i=0;i<4000;i++)
                {
                    f.Point.X = 200 + (i % 1200);
                    ok &= None(guard.Evaluate(f, right, i * 40, true));
                }
                Check(ok, "4000 frames of continuous movement");
                guard = new Guard(); ok = true;
                for (int i=0;i<100;i++)
                    ok &= None(guard.Evaluate(normal, Input(i%2==0?30:-30,0), i * 40, true));
                Check(ok, "direction changes do not trigger movement");
                guard = new Guard();
                int count = 0;
                for (int i=0;i<80;i++)
                    if (!None(guard.Evaluate(normal, right, i * 40, true))) count++;
                Check(count == 3, "avoid tug of war with other apps");
                Motion motion = new Motion();
                motion.Add(40,0,10);
                Check(motion.Take(100).Count == 0, "delayed input discarded");
                motion.Add(12,0,150); motion.Add(13,-6,161);
                Input m = motion.Take(170);
                Check(m.Count == 2 && m.X == 25 && m.Y == -6 && motion.Take(171).Count == 0,
                    "relative input used once");
                motion.Add(500,500,0); motion.Add(2,2,100);
                Check(motion.Take(101).X == 2, "stale input not mixed with recent movement");
                var service = new Service();
                service.Paused = true; service.Delta(30,0); service.Tick();
                Check(service.LastInput == -1 && service.Helps == 0 && service.Freed == 0, "paused service");
                foreach (State s in Enum.GetValues(typeof(State)))
                    using (Icon ic = Badge.Create(s)) Check(ic.Width >= 16, "tray icon " + s);
                Check(Native.Desktop().Width > 0 && Native.Displays > 0, "Windows display metrics");
                Console.WriteLine("PASS: " + total);
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }
    }
}
