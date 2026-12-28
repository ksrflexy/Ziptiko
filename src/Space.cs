using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static Flexy.Core;
namespace Flexy
{
class Node
{
    public string Path;
    public long Bytes;
    public int Count;
    public Node Parent;
    public Dictionary<string, Node> Children = new Dictionary<string, Node>(StringComparer.OrdinalIgnoreCase);
    public Node(string path, Node parent = null)
    {
        Path = path;
        Parent = parent;
    }
    public void Insert(Entry file)
    {
        var folder = System.IO.Path.GetDirectoryName(file.Path);
        var dirs = new Stack<string>();
        while (!String.Equals(folder, Path, StringComparison.OrdinalIgnoreCase) && folder != null)
        {
            dirs.Push(folder);
            folder = System.IO.Path.GetDirectoryName(folder);
        }
        if (folder == null)
            return;
        var here = this;
        while (true)
        {
            here.Bytes += file.Bytes;
            here.Count++;
            if (dirs.Count == 0)
                return;
            string next = dirs.Pop();
            Node child;
            if (!here.Children.TryGetValue(next, out child))
                here.Children[next] = child = new Node(next, here);
            here = child;
        }
    }
}
class Tool : Frame
{
    public const string Id = "Space", Tint = "B6A0FF";
    Rows list;
    Pad map;
    Label path;
    Chip start, back, export;
    Node view;
    CancellationTokenSource cancel;
    List<Entry> top = new List<Entry>();
    List<Node> visible = new List<Node>();
    List<Tuple<Rectangle, Node>> hits = new List<Tuple<Rectangle, Node>>();
    Color[] colors = new[] { "BBA4FF", "79D8CD", "FFB281", "9ABFFF", "F79BBB", "BADF89", "F4D475", "94C6F9" }
                         .Select(UI.Hex)
                         .ToArray();
    public Tool()
        : base(T("Alan haritası   /   Klasör boyutları ve en büyük dosyalar",
                 "Storage map   /   Folder sizes and largest files"))
    {
        start = B(T("Klasör tara", "Scan folder"), 26, 106, 144, Begin, true);
        back = B(T("Üst düzey", "Up a level"), 180, 106, 123, () => ShowNode(view.Parent));
        back.Enabled = false;
        path = L(T("Bir klasör seçerek başla", "Select a folder to start"), 315, 106, 450, 38);
        export = B("CSV", 794, 106, 116, Export);
        export.Enabled = false;
        map = P(26, 162, 535, 382, Draw);
        map.MouseClick += (s, e) =>
        {
            foreach (var h in hits.ToArray())
                if (h.Item1.Contains(e.Location) && h.Item2 != null)
                {
                    ShowNode(h.Item2);
                    break;
                }
        };
        list = Add(new Rows(), 577, 162, 333, 378);
        list.DoubleClick += (s, e) =>
        {
            if (list.Current != null)
                Reveal((string)list.Current.Data);
        };
        Status.Text = T("Kutuya tıkla ve alt klasöre gir. Dosyaya çift tıklayarak konumunu aç.",
                        "Click a tile to explore. Double-click a file to reveal it.");
        FormClosed += (s, e) =>
        {
            if (cancel != null)
                cancel.Cancel();
        };
    }
    async void Begin()
    {
        if (cancel != null)
        {
            cancel.Cancel();
            return;
        }
        string dir = Folder();
        if (dir == null)
            return;
        dir = new DirectoryInfo(dir).FullName;
        cancel = new CancellationTokenSource();
        var ct = cancel.Token;
        var root = new Node(dir);
        var scan = new Scan();
        var files = new List<Entry>();
        back.Enabled = export.Enabled = map.Enabled = false;
        start.Text = T("Durdur", "Cancel");
        LockSettings(true);
        try
        {
            Status.Text = T("Boyutlar hesaplanıyor…", "Calculating sizes…");
            await Task.Run(
                () => scan.Walk(dir, ct,
                                f =>
                                {
                                    root.Insert(f);
                                    files.Add(f);
                                    if (files.Count >= 500)
                                        files = files.OrderByDescending(x => x.Bytes).Take(100).ToList();
                                    if (scan.Count % 5000 == 0)
                                    {
                                        int n = scan.Count;
                                        Put(this, () => Status.Text = n.ToString("N0") +
                                                                      T(" dosya tarandı", " files scanned"));
                                    }
                                }));
            ct.ThrowIfCancellationRequested();
            if (IsDisposed)
                return;
            top = files.OrderByDescending(x => x.Bytes).Take(100).ToList();
            list.Set(top.Select(x => new Row(Path.GetFileName(x.Path), x.Path, Core.Size(x.Bytes), x.Path)));
            ShowNode(root);
            Status.Text = T("En büyük 100 dosya sağda • Çift tıkla ve konumunu aç • Atlanan: ",
                            "Top 100 files on right • Double-click to reveal • Skipped: ") +
                          scan.Skipped;
        }
        catch (OperationCanceledException)
        {
            Status.Text = T("Tarama durdu.", "Scan cancelled.");
        }
        catch (Exception ex)
        {
            Warn(ex.Message);
        }
        finally
        {
            cancel.Dispose();
            cancel = null;
            if (!IsDisposed)
            {
                LockSettings(false);
                start.Text = T("Klasör tara", "Scan folder");
                export.Enabled = view != null;
                back.Enabled = view != null && view.Parent != null;
                map.Enabled = true;
            }
        }
    }
    void ShowNode(Node n)
    {
        if (n == null)
            return;
        view = n;
        path.Text = n.Path;
        back.Enabled = n.Parent != null;
        visible = n.Children.Values.Where(v => v.Bytes > 0).OrderByDescending(v => v.Bytes).Take(13).ToList();
        var rest = n.Bytes - visible.Sum(v => v.Bytes);
        if (rest > 0)
            visible.Add(new Node(T("Dosyalar + diğer", "Files + other")) { Bytes = rest });
        map.Invalidate();
    }
    void Draw(Graphics g)
    {
        hits.Clear();
        UI.Fill(g, UI.Panel, 0, 0, 534, 381);
        if (view == null)
        {
            UI.Text(g, T("Disk alanını keşfet", "Explore your drive"), 24, 24, 482, 45, UI.Ink, 26, true);
            UI.Text(g, T("Dosyalar taşınmaz veya silinmez.", "Read-only scan. No files moved or deleted."),
                    24, 74, 488, 30, UI.Dim);
            foreach (var d in DriveInfo.GetDrives()
                         .Where(x => x.DriveType == DriveType.Fixed && x.IsReady)
                         .Take(4)
                         .Select((v, i) => new { v, i }))
            {
                int y = 135 + d.i * 56;
                UI.Text(g, d.v.Name, 24, y, 100, 20, UI.Ink, 15, true);
                UI.Text(g,
                        Core.Size(d.v.AvailableFreeSpace) + " / " + Core.Size(d.v.TotalSize) +
                            T(" boş", " free"),
                        130, y, 370, 20, UI.Dim, 14, false, true);
                UI.Bar(g, 24, y + 28, 476, 7, 1 - d.v.TotalFreeSpace / (double)Math.Max(1, d.v.TotalSize),
                       UI.Accent);
            }
            return;
        }
        UI.Text(g, Core.Size(view.Bytes), 14, 6, 255, 44, UI.Ink, 25, true);
        UI.Text(g, view.Count.ToString("N0") + T(" dosya", " files"), 265, 8, 248, 40, UI.Dim, 14, false,
                true);
        if (visible.Count > 0)
            Tile(g, new Rectangle(10, 57, 515, 315), 0, visible.Count);
    }
    void Tile(Graphics g, Rectangle r, int i, int end)
    {
        if (r.Width < 6 || r.Height < 6)
            return;
        if (end - i == 1)
        {
            Node n = visible[i];
            hits.Add(Tuple.Create(r, n.Parent == null ? null : n));
            UI.Fill(g, colors[i % colors.Length], r.X, r.Y, r.Width - 4, r.Height - 4, 8);
            if (r.Height > 28)
            {
                UI.Text(g, n.Parent == null ? n.Path : Path.GetFileName(n.Path), r.X + 6, r.Y + 5,
                        r.Width - 16, 20, UI.Hex("18172B"), 13, true);
                if (r.Height > 55)
                    UI.Text(g, Core.Size(n.Bytes), r.X + 6, r.Y + 26, r.Width - 16, 19, UI.Hex("18172B"), 12);
            }
            return;
        }
        double total = visible.GetRange(i, end - i).Sum(n => (double)n.Bytes), sum = 0;
        int mid = i;
        do
        {
            sum += visible[mid++].Bytes;
        } while (mid < end - 1 && sum < total * .5);
        bool wide = r.Width >= r.Height;
        int k = (int)(sum / total * (wide ? r.Width : r.Height));
        var a = r;
        var b = r;
        if (wide)
        {
            a.Width = k;
            b.X += k;
            b.Width -= k;
        }
        else
        {
            a.Height = k;
            b.Y += k;
            b.Height -= k;
        }
        Tile(g, a, i, mid);
        Tile(g, b, mid, end);
    }
    void Export()
    {
        using (var d =
                   new SaveFileDialog { Filter = "CSV|*.csv",
                                        FileName = "Flexy-Space.csv" }) if (d.ShowDialog() == DialogResult.OK)
            File.WriteAllLines(d.FileName,
                               new[] { "path,bytes" }.Concat(top.Select(x => Csv(x.Path) + "," + x.Bytes)),
                               System.Text.Encoding.UTF8);
    }
}
}
