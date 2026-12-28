using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Reflection;
using System.Threading.Tasks;
[assembly:AssemblyCompany("Flexy Labs")]
[assembly:AssemblyProduct("Flexy Desktop")]
[assembly:AssemblyVersion("0.9.0.0")]
[assembly:AssemblyCopyright("Batuhan Keser")]
namespace Flexy
{
static class Core
{
    public static string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FlexyDesktop", Tool.Id);
    public static string Read(string key, string fallback = "")
    {
        try
        {
            return File.ReadAllText(Path.Combine(Dir, key + ".txt"));
        }
        catch
        {
            return fallback;
        }
    }
    public static void Save(string key, string val)
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(Path.Combine(Dir, key + ".txt"), val);
    }
    public static bool English = Read("language", "tr") == "en", Light = Read("mode") == "light", Again;
    public static string T(string tr, string en) { return English ? en : tr; }
    public static string Size(long n)
    {
        double d = n;
        int i = 0;
        while (d >= 1024 && i < 4)
        {
            d /= 1024;
            i++;
        }
        return d.ToString(i == 0 ? "0" : "0.0") + " " + new[] { "B", "KB", "MB", "GB", "TB" }[i];
    }
    public static string Folder()
    {
        using (var d =
                   new FolderBrowserDialog { ShowNewFolderButton = false,
                                             Description = T("Bir klasör seç",
                                                             "Choose a folder") }) return d.ShowDialog() ==
                DialogResult.OK
            ? d.SelectedPath
            : null;
    }
    public static void Reveal(string file)
    {
        if (!File.Exists(file) && !Directory.Exists(file))
            return;
        Process.Start("explorer.exe", "/select,\"" + file + "\"");
    }
    public static void Open(string path)
    {
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
    public static bool Ask(string msg)
    {
        return MessageBox.Show(msg, "Flexy " + Tool.Id, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                               MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }
    public static void Warn(string msg)
    {
        MessageBox.Show(msg, "Flexy " + Tool.Id, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
    public static System.Windows.Forms.Timer Every(Form owner, int ms, Action action)
    {
        var t = new System.Windows.Forms.Timer { Interval = ms };
        t.Tick += (s, e) =>
        {
            if (!owner.IsDisposed)
                action();
        };
        owner.Disposed += (s, e) => t.Dispose();
        t.Start();
        return t;
    }
    public static void Put(Control c, Action a)
    {
        try
        {
            if (c.IsHandleCreated && !c.IsDisposed)
                c.BeginInvoke((Action)(() =>
                                       {
                                           if (!c.IsDisposed)
                                               a();
                                       }));
        }
        catch (InvalidOperationException)
        {
        }
    }
    public static string Csv(string s)
    {
        return "\"" + ("=+-@\t\r".Contains(s.TrimStart().FirstOrDefault()) ? "'" : "") +
               s.Replace("\"", "\"\"") + "\"";
    }
    [STAThread]
    public static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += (s, e) => Warn(e.Exception.Message);
        try
        {
            using (var single = new System.Threading.Mutex(false, @"Local\FlexyDesktop." + Tool.Id))
            {
                bool acquired;
                try
                {
                    acquired = single.WaitOne(0);
                }
                catch (System.Threading.AbandonedMutexException)
                {
                    acquired = true;
                }
                if (!acquired)
                {
                    Warn(T("Zaten açık. Görev çubuğunu kontrol et.", "Already open. Check your taskbar."));
                    return;
                }
                do
                {
                    Again = false;
                    using (var app = new Tool()) Application.Run(app);
                } while (Again);
                single.ReleaseMutex();
            }
        }
        catch (Exception ex)
        {
            Warn(ex.Message);
        }
    }
}
static class UI
{
    public static Color Hex(string h) { return ColorTranslator.FromHtml("#" + h); }
    public static Color Bg
    {
        get {
            return Hex(Core.Light ? "F1F4F8" : "10131A");
        }
    }
    public static Color Panel
    {
        get {
            return Hex(Core.Light ? "FFFFFF" : "1A1F2A");
        }
    }
    public static Color Ink
    {
        get {
            return Hex(Core.Light ? "131D30" : "F3F6FF");
        }
    }
    public static Color Dim
    {
        get {
            return Hex(Core.Light ? "526078" : "A2AFC6");
        }
    }
    public static Color Edge
    {
        get {
            return Hex(Core.Light ? "DCE2EE" : "2B3343");
        }
    }
    public static Color Accent
    {
        get {
            return Hex(Tool.Tint);
        }
    }
    public static Color Active
    {
        get {
            return Mix(Panel, Accent, Core.Light? .4: .17);
        }
    }
    public static Color Mix(Color a, Color b, double t)
    {
        return Color.FromArgb((int)(a.R * (1 - t) + b.R * t), (int)(a.G * (1 - t) + b.G * t),
                              (int)(a.B * (1 - t) + b.B * t));
    }
    public static Font Face(float px = 14, bool bold = false)
    {
        return new Font("Segoe UI", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
    }
    public static void Text(Graphics g, string text, int x, int y, int w, int h, Color col, float size = 14,
                            bool bold = false, bool right = false)
    {
        if (w <= 0 || h <= 0)
            return;
        using (var f = Face(size, bold)) using (var b = new SolidBrush(col)) using (
            var fmt = new StringFormat { Alignment = right ? StringAlignment.Far : StringAlignment.Near,
                                         LineAlignment = StringAlignment.Center,
                                         Trimming = StringTrimming.EllipsisCharacter,
                                         FormatFlags = StringFormatFlags.NoWrap })
            g.DrawString(text ?? "", f, b, new RectangleF(x, y, w, h), fmt);
    }
    public static GraphicsPath Shape(Rectangle r, int rad = 12)
    {
        int n = Math.Max(1, Math.Min(rad * 2, Math.Min(r.Width, r.Height)));
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, n, n, 180, 90);
        p.AddArc(r.Right - n, r.Y, n, n, 270, 90);
        p.AddArc(r.Right - n, r.Bottom - n, n, n, 0, 90);
        p.AddArc(r.X, r.Bottom - n, n, n, 90, 90);
        p.CloseFigure();
        return p;
    }
    public static void Fill(Graphics g, Color c, int x, int y, int w, int h, int rad = 12)
    {
        if (w < 1 || h < 1)
            return;
        using (var p = Shape(new Rectangle(x, y, w, h), rad)) using (var b = new SolidBrush(c))
            g.FillPath(b, p);
    }
    public static void Mark(Graphics g, int x, int y, int s)
    {
        var save = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(s / 48f, s / 48f);
        Fill(g, Accent, 0, 0, 48, 48, 14);
        using (var b = new SolidBrush(Hex("101522")))
        {
            g.FillPolygon(
                b, new[] { new Point(10, 13), new Point(39, 13), new Point(34, 20), new Point(17, 20) });
            g.FillPolygon(b, new[] { new Point(17, 23), new Point(32, 23), new Point(27, 30),
                                     new Point(24, 30), new Point(24, 37), new Point(17, 37) });
        }
        g.Restore(save);
    }
    public static void Bar(Graphics g, int x, int y, int w, int h, double fraction, Color c)
    {
        Fill(g, Edge, x, y, w, h, 5);
        Fill(g, c, x, y, (int)(w * Math.Min(1, Math.Max(0, fraction))), h, 5);
    }
}
class Pad : Control
{
    public Action<Graphics> Render;
    public Pad()
    {
        DoubleBuffered = true;
        BackColor = UI.Bg;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (Render != null)
            Render(g);
    }
}
class Chip : Button
{
    bool hover;
    public bool Primary;
    public Chip()
    {
        FlatStyle = FlatStyle.Flat;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        UseMnemonic = false;
    }
    protected override void OnMouseEnter(EventArgs e)
    {
        hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color bg = Primary ? UI.Accent : UI.Edge;
        UI.Fill(g,
                !Enabled ? UI.Panel
                : hover  ? UI.Mix(bg, UI.Ink, .16)
                         : bg,
                0, 0, Width - 1, Height - 1, 9);
        if (Focused && ShowFocusCues)
            using (var p = UI.Shape(new Rectangle(1, 1, Width - 4, Height - 4), 9)) using (
                var pen = new Pen(UI.Ink)) g.DrawPath(pen, p);
        using (var f = UI.Face(14, true)) TextRenderer.DrawText(
            g, Text, f, ClientRectangle,
            !Enabled  ? UI.Dim
            : Primary ? UI.Hex("101522")
                      : UI.Ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}
class Row
{
    public string Title, Note, Value;
    public object Data;
    public Row(string title, string note, string value, object data = null)
    {
        Title = title;
        Note = note;
        Value = value;
        Data = data;
    }
    public override string ToString() { return Title; }
}
class Rows : ListBox
{
    public Row Current
    {
        get {
            return SelectedItem as Row;
        }
    }
    public Rows()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        BorderStyle = BorderStyle.None;
        IntegralHeight = false;
        ItemHeight = 54;
        BackColor = UI.Panel;
        ForeColor = UI.Ink;
    }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count)
            return;
        var row = (Row)Items[e.Index];
        var g = e.Graphics;
        int w = e.Bounds.Width, y = e.Bounds.Top;
        bool selected = (e.State & DrawItemState.Selected) != 0;
        using (var b = new SolidBrush(selected ? UI.Active : UI.Panel)) g.FillRectangle(b, e.Bounds);
        if (selected)
            UI.Fill(g, UI.Accent, 0, y + 9, 4, 36, 2);
        UI.Text(g, row.Title, 14, y + 4, w - 160, 24, UI.Ink, 15, true);
        UI.Text(g, row.Note, 14, y + 27, w - 24, 21, UI.Dim, 12);
        UI.Text(g, row.Value, w - 148, y + 4, 132, 24, Core.Light ? UI.Ink : UI.Accent, 14, true, true);
        using (var pen = new Pen(UI.Edge)) g.DrawLine(pen, 12, y + 53, w - 12, y + 53);
    }
    public void Set(IEnumerable<Row> rows)
    {
        BeginUpdate();
        try
        {
            Items.Clear();
            Items.AddRange(rows.ToArray());
            if (Items.Count > 0)
                SelectedIndex = 0;
        }
        finally
        {
            EndUpdate();
        }
    }
}
class Frame : Form
{
    public Label Status;
    public Chip Mode, Language;
    protected T Add<T>(T c, int x, int y, int w, int h)
        where T : Control
    {
        c.SetBounds(x, y, w, h);
        Controls.Add(c);
        return c;
    }
    protected Label L(string text, int x, int y, int w, int h = 26, int size = 14, bool bold = false)
    {
        return Add(new Label { Text = text, Font = UI.Face(size, bold), ForeColor = bold ? UI.Ink : UI.Dim,
                               AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft,
                               UseMnemonic = false },
                   x, y, w, h);
    }
    protected Chip B(string title, int x, int y, int w, Action click, bool primary = false, int h = 38)
    {
        var b = Add(new Chip { Text = title, Primary = primary }, x, y, w, h);
        b.Click += (s, e) => click();
        return b;
    }
    protected Pad P(int x, int y, int w, int h, Action<Graphics> render)
    {
        return Add(new Pad { Render = render }, x, y, w, h);
    }
    protected TextBox Input(int x, int y, int w)
    {
        return Add(new TextBox { Font = UI.Face(18), ForeColor = UI.Ink, BackColor = UI.Panel,
                                 BorderStyle = BorderStyle.FixedSingle },
                   x, y, w, 32);
    }
    protected void Switch(bool lang)
    {
        if (!Mode.Enabled || !Language.Enabled)
            return;
        if (lang)
        {
            Core.English = !Core.English;
            Core.Save("language", Core.English ? "en" : "tr");
        }
        else
        {
            Core.Light = !Core.Light;
            Core.Save("mode", Core.Light ? "light" : "dark");
        }
        Core.Again = true;
        Close();
    }
    protected void LockSettings(bool locked) { Mode.Enabled = Language.Enabled = !locked; }
    public Frame(string subtitle)
    {
        Text = "Flexy " + Tool.Id;
        Font = UI.Face();
        AutoScaleMode = AutoScaleMode.None;
        BackColor = UI.Bg;
        ForeColor = UI.Ink;
        ClientSize = new Size(936, 616);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        KeyPreview = true;
        DoubleBuffered = true;
        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch
        {
        }
        P(26, 22, 50, 50, g => UI.Mark(g, 0, 0, 48));
        L(Text, 88, 15, 510, 36, 25, true);
        L(subtitle, 90, 49, 655, 24, 13);
        Mode = B(Core.Light ? Core.T("Koyu", "Dark") : Core.T("Açık tema", "Light"), 740, 24, 108,
                 () => Switch(false));
        Language = B(Core.English ? "TR" : "EN", 856, 24, 54, () => Switch(true));
        Status = L("", 26, 572, 768, 28, 13);
        L("FLEXY   /   0.9", 804, 572, 118, 28, 12, true);
    }
    protected override void OnPaint(PaintEventArgs args)
    {
        base.OnPaint(args);
        using (var p = new Pen(UI.Edge))
        {
            args.Graphics.DrawLine(p, 26, 88, 910, 88);
            args.Graphics.DrawLine(p, 26, 561, 910, 561);
        }
    }
}
}
