using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using static Flexy.Core;
namespace Flexy
{
class Link : IDisposable
{
    public string Path, Name;
    public Icon Icon;
    public Link(string p, string label = null)
    {
        Path = p;
        Name = label ?? System.IO.Path.GetFileNameWithoutExtension(p);
        try
        {
            if (File.Exists(p))
                Icon = Icon.ExtractAssociatedIcon(p);
        }
        catch
        {
        }
    }
    public void Dispose()
    {
        if (Icon != null)
            Icon.Dispose();
    }
}
class Widget : Form
{
    Point origin;
    bool moving;
    readonly Cpu cpu = new Cpu();
    double load = -1;
    Memory ram;
    History history = new History();
    public Widget()
    {
        Text = "Flexy Pulse";
        DoubleBuffered = true;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(264, 207);
        var area = Screen.PrimaryScreen.WorkingArea;
        int x, y;
        if (!int.TryParse(Read("wx"), out x) || !int.TryParse(Read("wy"), out y) ||
            !Screen.AllScreens.Any(s => s.WorkingArea.Contains(new Rectangle(x, y, 264, 207))))
        {
            x = area.Right - 284;
            y = area.Top + 20;
        }
        Location = new Point(x, y);
        using (var p = UI.Shape(ClientRectangle, 23)) Region = new Region(p);
        BackColor = UI.Panel;
        TopMost = Read("always") == "1";
        Cursor = Cursors.SizeAll;
        MouseDown += (s, e) =>
        {
            moving = e.Button == MouseButtons.Left;
            origin = e.Location;
        };
        MouseMove += (s, e) =>
        {
            if (moving)
                Location = new Point(Left + e.X - origin.X, Top + e.Y - origin.Y);
        };
        MouseUp += (s, e) =>
        {
            if (moving)
            {
                moving = false;
                Save("wx", Left.ToString());
                Save("wy", Top.ToString());
            }
        };
        Every(this, 1000,
              () =>
              {
                  if (Visible)
                  {
                      load = cpu.Next();
                      history.Add(load);
                      ram = Memory.Get();
                      Invalidate();
                  }
              });
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        UI.Text(g, DateTime.Now.ToString("HH:mm"), 14, 3, 184, 59, UI.Ink, 43, true);
        UI.Mark(g, 207, 18, 35);
        UI.Text(g,
                DateTime.Now.ToString("dddd, dd MMMM", System.Globalization.CultureInfo.GetCultureInfo(
                                                           English ? "en-US" : "tr-TR")),
                19, 58, 218, 28, UI.Dim, 14);
        UI.Text(g, "CPU   " + (load < 0 ? "—" : load.ToString("0") + "%"), 18, 91, 109, 20, UI.Ink, 13, true);
        UI.Text(g, "RAM   " + ram.Load + "%", 123, 91, 119, 20, UI.Ink, 13, true, true);
        history.Chart(g, 19, 118, 224, 47, UI.Accent);
        UI.Bar(g, 19, 180, 224, 7, ram.Load / 100.0, UI.Hex("62D5B0"));
    }
}
class Tool : Form
{
    public const string Id = "Dock", Tint = "8FAAFF";
    public const int Gap = 60;
    List<Link> links = new List<Link>();
    List<double> levels = new List<double>();
    ContextMenuStrip menu = new ContextMenuStrip();
    ToolTip hint = new ToolTip { InitialDelay = 250, ReshowDelay = 100 };
    NotifyIcon tray;
    Widget widget;
    int hot = -1, drop = -1, wait;
    Point press;
    bool top = Read("top") == "1", hide = Read("hide") == "1", compact = Read("compact") == "1",
         moving = false, hidden = false;
    string clock = "";
    uint mem;
    int Pitch
    {
        get {
            return compact ? 48 : Gap;
        }
    }
    Rectangle Area
    {
        get {
            return Screen.PrimaryScreen.WorkingArea;
        }
    }
    int Limit
    {
        get {
            return Math.Max(1, Math.Min(20, (Area.Width - 222) / Pitch));
        }
    }
    public Tool()
    {
        FormBorderStyle = FormBorderStyle.None;
        Text = "Flexy Dock";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = UI.Panel;
        DoubleBuffered = true;
        TopMost = true;
        AllowDrop = true;
        Cursor = Cursors.Hand;
        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch
        {
        }
        tray = new NotifyIcon { Icon = Icon ?? SystemIcons.Application, Text = "Flexy Dock", Visible = true };
        tray.MouseClick += (s, e) =>
        {
            SetHidden(false);
            MenuAt(-1, true);
        };
        widget = new Widget();
        widget.MouseClick += (s, e) =>
        {
            if (e.Button == MouseButtons.Right)
                MenuAt(-1, true);
        };
        string sys = Environment.SystemDirectory;
        var defaults = new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                                            "explorer.exe"),
                               Path.Combine(sys, "notepad.exe"), Path.Combine(sys, "calc.exe"),
                               Path.Combine(sys, "mspaint.exe"), Path.Combine(sys, "taskmgr.exe") };
        foreach (var path in Read("links", String.Join("\n", defaults))
                     .Split('\n')
                     .Where(Allowed)
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .Take(20))
            links.Add(new Link(path));
        ArrangeDock();
        MouseMove += Hover;
        MouseLeave += (s, e) =>
        {
            if (!moving)
            {
                hot = -1;
                hint.Hide(this);
            }
        };
        MouseDown += (s, e) =>
        {
            press = e.Location;
            drop = e.Button == MouseButtons.Left ? IndexAt(e.X) : -1;
        };
        MouseUp += ClickDock;
        DragEnter += (s, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
        };
        DragDrop += (s, e) =>
        {
            foreach (string path in (string[])e.Data.GetData(DataFormats.FileDrop))
                Pin(path);
        };
        Shown += (s, e) =>
        {
            if (Read("widget", "1") == "1")
                widget.Show();
        };
        Every(this, 32, Animate);
        Every(this, 1000,
              () =>
              {
                  if (Width != DesiredWidth() || Left != Area.Left + (Area.Width - Width) / 2 ||
                      Top != PositionY())
                      ArrangeDock();
                  clock = DateTime.Now.ToString("HH:mm");
                  mem = Memory.Get().Load;
                  Invalidate();
              });
        FormClosed += (s, e) =>
        {
            tray.Visible = false;
            tray.Dispose();
            widget.Dispose();
            hint.Dispose();
            menu.Dispose();
            foreach (var v in links)
                v.Dispose();
        };
    }
    protected override bool ShowWithoutActivation
    {
        get {
            return true;
        }
    }
    static bool Allowed(string path)
    {
        return !String.IsNullOrWhiteSpace(path) && !path.StartsWith(@"\\") && Path.IsPathRooted(path) &&
               (Directory.Exists(path) ||
                (File.Exists(path) &&
                 new[] { ".exe", ".lnk" }.Contains(Path.GetExtension(path).ToLowerInvariant())));
    }
    int Count
    {
        get {
            return Math.Min(Limit, links.Count);
        }
    }
    int DesiredWidth() { return 207 + Pitch * Count; }
    int PositionY() { return top ? Area.Top + (hidden ? 0 : 7) : Area.Bottom - Height - (hidden ? 0 : 7); }
    void ArrangeDock()
    {
        int w = DesiredWidth();
        Height = hidden ? 7 : compact ? 68 : 84;
        Width = w;
        Location = new Point(Area.Left + (Area.Width - w) / 2, PositionY());
        using (var p = UI.Shape(ClientRectangle, hidden ? 3 : 22))
        {
            var old = Region;
            Region = new Region(p);
            if (old != null)
                old.Dispose();
        }
        while (levels.Count < Count)
            levels.Add(0);
        Invalidate();
    }
    void SetHidden(bool v)
    {
        wait = 0;
        if (hidden == v)
            return;
        hidden = v;
        hot = -1;
        ArrangeDock();
    }
    int IndexAt(int x)
    {
        if (x < 62)
            return -2;
        if (x >= 62 + Count * Pitch)
            return x < 108 + Count * Pitch ? -3 : -4;
        return (x - 62) / Pitch;
    }
    void Hover(object sender, MouseEventArgs e)
    {
        if (hidden)
        {
            SetHidden(false);
            return;
        }
        if (drop >= 0 && Math.Abs(press.X - e.X) > 7)
            moving = true;
        int i = IndexAt(e.X);
        if (i == hot)
            return;
        hot = i;
        string message = i >= 0    ? links[i].Name
                         : i == -3 ? T("Uygulama ekle", "Pin an app")
                         : i == -4 ? T("Saat ve sistem bileşeni", "Clock and system widget")
                                   : T("Dock ayarları • Sağ tık", "Dock settings • Right click");
        hint.SetToolTip(this, message);
    }
    void Animate()
    {
        if (hide && !hidden && !menu.Visible && !moving && !Bounds.Contains(Cursor.Position))
        {
            if (++wait >= 70)
                SetHidden(true);
        }
        else
            wait = 0;
        if (hidden)
            return;
        bool draw = false;
        for (int i = 0; i < Count; i++)
        {
            double goal = hot == i ? 1 : hot >= 0 && Math.Abs(hot - i) == 1 ? .22 : 0;
            if (Math.Abs(goal - levels[i]) > .008)
            {
                levels[i] += (goal - levels[i]) * .32;
                draw = true;
            }
        }
        if (draw)
            Invalidate();
    }
    void Persist()
    {
        Save("links", String.Join("\n", links.Select(l => l.Path)));
        hot = -1;
        ArrangeDock();
    }
    void Pin(string p)
    {
        if (!Allowed(p))
        {
            Warn(T("Yerel bir .exe, .lnk veya klasör seç.", "Select a local .exe, .lnk or folder."));
            return;
        }
        if (links.Any(l => String.Equals(p, l.Path, StringComparison.OrdinalIgnoreCase)))
            return;
        if (links.Count >= Limit)
        {
            Warn(T("Çubuk dolu. Bir kısayol kaldır.", "Dock full. Remove a shortcut."));
            return;
        }
        links.Add(new Link(p));
        Persist();
    }
    void Browse()
    {
        using (var d = new OpenFileDialog { Filter = "Windows|*.exe;*.lnk",
                                            DereferenceLinks = false }) if (d.ShowDialog() == DialogResult.OK)
            Pin(d.FileName);
    }
    void ToggleWidget()
    {
        if (widget.Visible)
            widget.Hide();
        else
            widget.Show();
        Save("widget", widget.Visible ? "1" : "0");
    }
    void ClickDock(object sender, MouseEventArgs e)
    {
        int index = IndexAt(e.X);
        int from = drop;
        drop = -1;
        if (moving)
        {
            moving = false;
            if (from >= 0 && from < Count && index >= 0 && from != index)
            {
                var x = links[from];
                links.RemoveAt(from);
                links.Insert(index, x);
                Persist();
            }
            return;
        }
        if (e.Button == MouseButtons.Right || index == -2)
        {
            MenuAt(index, false);
            return;
        }
        if (e.Button != MouseButtons.Left)
            return;
        if (index == -3)
            Browse();
        else if (index == -4)
            ToggleWidget();
        else if (index >= 0)
            Open(links[index].Path);
    }
    void MenuAt(int index, bool pointer)
    {
        while (menu.Items.Count > 0)
        {
            var first = menu.Items[0];
            menu.Items.RemoveAt(0);
            first.Dispose();
        }
        Action<string, Action> add = (text, fn) => menu.Items.Add(text, null, (s, e) => fn());
        if (index >= 0 && index < Count)
        {
            var v = links[index];
            add(T("Konumu göster", "Reveal location"), () => Reveal(v.Path));
            add(T("Kaldır • ", "Unpin • ") + v.Name, () =>
                                                     {
                                                         links.Remove(v);
                                                         v.Dispose();
                                                         Persist();
                                                     });
            menu.Items.Add(new ToolStripSeparator());
        }
        add(T("Uygulama ekle…", "Pin app…"), Browse);
        add(T("Klasör ekle…", "Pin folder…"), () =>
                                              {
                                                  string p = Folder();
                                                  if (p != null)
                                                      Pin(p);
                                              });
        add(T("Windows ayarları", "Windows settings"), () => Open("ms-settings:"));
        menu.Items.Add(new ToolStripSeparator());
        add((widget.Visible ? "✓  " : "") + T("Masaüstü bileşeni", "Desktop widget"), ToggleWidget);
        add((widget.TopMost ? "✓  " : "") + T("Bileşeni üstte tut", "Widget always on top"),
            () =>
            {
                widget.TopMost = !widget.TopMost;
                Save("always", widget.TopMost ? "1" : "0");
            });
        add((hide ? "✓  " : "") + T("Otomatik gizle", "Auto-hide"), () =>
                                                                    {
                                                                        hide = !hide;
                                                                        Save("hide", hide ? "1" : "0");
                                                                        SetHidden(false);
                                                                    });
        add(top ? T("Alta taşı", "Move to bottom") : T("Üste taşı", "Move to top"), () =>
                                                                                    {
                                                                                        top = !top;
                                                                                        Save("top",
                                                                                             top ? "1" : "0");
                                                                                        ArrangeDock();
                                                                                    });
        add((compact ? "✓  " : "") + T("Kompakt", "Compact"), () =>
                                                              {
                                                                  compact = !compact;
                                                                  Save("compact", compact ? "1" : "0");
                                                                  ArrangeDock();
                                                              });
        add(Light ? T("Koyu tema", "Dark theme") : T("Açık tema", "Light theme"),
            () =>
            {
                Light = !Light;
                Save("mode", Light ? "light" : "dark");
                BackColor = widget.BackColor = UI.Panel;
                widget.Invalidate();
                Invalidate();
            });
        add(English ? "Türkçe" : "English", () =>
                                            {
                                                English = !English;
                                                Save("language", English ? "en" : "tr");
                                            });
        menu.Items.Add(new ToolStripSeparator());
        add(T("Dock'u kapat", "Quit Flexy Dock"), Close);
        if (pointer)
            menu.Show(Cursor.Position);
        else
            menu.Show(this, new Point(0, top ? Height : 0),
                      top ? ToolStripDropDownDirection.BelowRight : ToolStripDropDownDirection.AboveRight);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        if (hidden)
        {
            UI.Fill(g, UI.Accent, Width / 2 - 55, 2, 110, 3, 2);
            return;
        }
        int y = Height / 2;
        UI.Mark(g, 12, y - 20, 40);
        UI.Fill(g, UI.Edge, 58, y - 21, 2, 42);
        for (int i = 0; i < Count; i++)
        {
            int mid = 62 + Pitch * i + Pitch / 2, n = (compact ? 31 : 39) + (int)(levels[i] * 13);
            int topY = y - n / 2 - (int)(levels[i] * 6);
            if (links[i].Icon != null)
                g.DrawIcon(links[i].Icon, new Rectangle(mid - n / 2, topY, n, n));
            else
            {
                UI.Fill(g, UI.Hex("FCD577"), mid - n / 2, topY + 4, n, n - 8, 6);
                UI.Text(g, "DIR", mid - 12, topY, 29, n, UI.Hex("282020"), 11, true);
            }
            if (hot == i)
                UI.Fill(g, UI.Accent, mid - 7, Height - 9, 14, 4, 2);
        }
        UI.Fill(g, UI.Edge, Width - 139, y - 16, 32, 32, 10);
        UI.Text(g, "+", Width - 133, y - 19, 28, 36, UI.Ink, 21, true);
        UI.Text(g, clock, Width - 94, y - 25, 86, 29, UI.Ink, 20, true);
        UI.Text(g, "RAM  " + mem + "%", Width - 94, y + 3, 88, 22, UI.Dim, 12, true);
    }
}
}
