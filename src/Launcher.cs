using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Text;
using static Flexy.Core;
namespace Flexy
{
class Item
{
    public string Name, Path, Key, Type;
    public Item(string name, string path, string type)
    {
        Name = name;
        Path = path;
        Type = type;
        Key = Normalize(name);
    }
    public static string Normalize(string s)
    {
        return new string(
                   s.Replace('ı', 'i')
                       .Replace('İ', 'I')
                       .Normalize(NormalizationForm.FormD)
                       .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                       .ToArray())
            .ToLowerInvariant();
    }
    public int Score(string q)
    {
        if (Key == q)
            return 1000;
        if (Key.StartsWith(q, StringComparison.Ordinal))
            return 600;
        if (Key.Contains(q))
            return 350;
        return q.Split(' ').All(x => Key.Contains(x)) ? 120 : 0;
    }
}
class Tool : Frame
{
    public const string Id = "Launcher", Tint = "FFBB76";
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(IntPtr window, int id, uint mods, uint key);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr window, int id);
    Rows results;
    TextBox query;
    List<Item> items = new List<Item>();
    string folder = Read("folder");
    bool registered;
    Chip pick, pin, reset;
    HashSet<string> favorites =
        new HashSet<string>(Read("pins").Split('\n'), StringComparer.OrdinalIgnoreCase);
    CancellationTokenSource cancel = new CancellationTokenSource();
    static readonly HashSet<string> documents = new HashSet<string>(
        ".pdf .txt .png .jpg .jpeg .webp .md .docx .pptx .xlsx .csv .mp3 .mp4 .wav .mkv".Split(' '),
        StringComparer.OrdinalIgnoreCase);
    public Tool()
        : base(T("Uygulamalar, belgeler ve Windows kısayolları", "Apps, documents and Windows shortcuts"))
    {
        L(T("Ara", "Find"), 26, 109, 65, 34, 16, true);
        query = Input(95, 111, 465);
        query.TextChanged += (s, e) => Filter();
        pick = B(T("Klasör ekle", "Pick folder"), 572, 104, 139,
                 () =>
                 {
                     var dir = Folder();
                     if (dir != null)
                     {
                         folder = dir;
                         Save("folder", dir);
                         Index();
                     }
                 });
        reset = B(T("Klasörü çıkar", "Clear folder"), 721, 104, 189,
                  () =>
                  {
                      folder = "";
                      Save("folder", "");
                      Index();
                  });
        results = Add(new Rows(), 26, 158, 884, 324);
        results.DoubleClick += (s, e) => Launch();
        L(T("↑ ↓   Seç      Enter   Aç      Esc   Küçült",
            "↑ ↓   Select       Enter   Open       Esc   Minimize"),
          26, 496, 435, 46, 14, true);
        pin = B(T("Sabitle / çöz", "Pin / unpin"), 492, 502, 139, Pin);
        B(T("Konumu aç", "Reveal"), 640, 502, 137,
          () =>
          {
              if (Current != null)
                  Reveal(Current.Path);
          });
        B(T("Aç", "Open"), 788, 502, 122, Launch, true);
        Shown += (s, e) =>
        {
            registered = RegisterHotKey(Handle, 41, 0x4001, 32);
            string key = "Alt + Space";
            if (!registered)
            {
                registered = RegisterHotKey(Handle, 41, 0x4006, 32);
                key = "Ctrl + Shift + Space";
            }
            Text += "   /   " + (registered ? key : T("Kısayol kullanımda", "Shortcut unavailable"));
            query.Focus();
            Index();
        };
        FormClosed += (s, e) =>
        {
            cancel.Cancel();
            if (registered)
                UnregisterHotKey(Handle, 41);
        };
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312 && m.WParam.ToInt32() == 41)
        {
            WindowState = FormWindowState.Normal;
            Activate();
            query.Focus();
            query.SelectAll();
        }
        base.WndProc(ref m);
    }
    protected override bool ProcessCmdKey(ref Message m, Keys k)
    {
        if (k == Keys.Escape)
        {
            WindowState = FormWindowState.Minimized;
            return true;
        }
        if (query != null && (query.Focused || results.Focused))
        {
            if (k == Keys.Enter)
            {
                Launch();
                return true;
            }
            if (k == Keys.Up || k == Keys.Down)
            {
                if (results.Items.Count > 0)
                    results.SelectedIndex =
                        Math.Min(results.Items.Count - 1,
                                 Math.Max(0, results.SelectedIndex + (k == Keys.Up ? -1 : 1)));
                return true;
            }
        }
        return base.ProcessCmdKey(ref m, k);
    }
    Item Current
    {
        get {
            return results.Current == null ? null : (Item)results.Current.Data;
        }
    }
    void Pin()
    {
        if (Current == null)
            return;
        string id = Current.Path;
        if (!favorites.Add(id))
            favorites.Remove(id);
        Save("pins", String.Join("\n", favorites.Where(s => s != "")));
        Filter();
    }
    void Filter()
    {
        string q = Item.Normalize(query.Text.Trim());
        results.Set(items.Select(v => new { v, score = v.Score(q), fav = favorites.Contains(v.Path) })
                        .Where(x => x.score > 0)
                        .OrderByDescending(x => x.score + (x.fav ? 200 : 0))
                        .ThenBy(x => x.v.Name)
                        .Take(100)
                        .Select(x => new Row((x.fav ? "★   " : "") + x.v.Name, x.v.Path, x.v.Type, x.v)));
    }
    void Launch()
    {
        var v = Current;
        if (v == null)
            return;
        if (v.Path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && !favorites.Contains(v.Path) &&
            !Ask(v.Path + "\n" + T("Bu kısayolu açmak istiyor musun?", "Open this shortcut?")))
            return;
        Open(v.Path);
        WindowState = FormWindowState.Minimized;
    }
    async void Index()
    {
        pick.Enabled = reset.Enabled = pin.Enabled = false;
        LockSettings(true);
        Status.Text = T("Dizin oluşturuluyor…", "Indexing…");
        var token = cancel.Token;
        try
        {
            var found = await Task.Run(
                () =>
                {
                    var data = new List<Item>();
                    foreach (var name in new[] { "notepad.exe", "calc.exe", "taskmgr.exe", "control.exe",
                                                 "mspaint.exe" })
                    {
                        var full = Path.Combine(Environment.SystemDirectory, name);
                        if (File.Exists(full))
                            data.Add(new Item(Path.GetFileNameWithoutExtension(name), full, "Windows"));
                    }
                    foreach (var special in new[] { Environment.SpecialFolder.Programs,
                                                    Environment.SpecialFolder.CommonPrograms })
                    {
                        string path = Environment.GetFolderPath(special);
                        if (Directory.Exists(path) && Scan.Local(path) && Scan.Plain(path))
                            new Scan().Walk(
                                path, token,
                                e =>
                                {
                                    if (e.Path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                                        data.Add(new Item(Path.GetFileNameWithoutExtension(e.Path), e.Path,
                                                          T("Uygulama", "App")));
                                },
                                12000);
                    }
                    if (Directory.Exists(folder))
                        new Scan().Walk(folder, token,
                                        e =>
                                        {
                                            string ext = Path.GetExtension(e.Path);
                                            if (documents.Contains(ext))
                                                data.Add(new Item(Path.GetFileName(e.Path), e.Path, ext));
                                        },
                                        30000);
                    return data;
                });
            if (IsDisposed)
                return;
            items = found;
            Filter();
            Status.Text = Text + "    •    " + items.Count +
                          T(" öğe  /  İlk 100 eşleşme", " items  /  First 100 matches");
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            Warn(e.Message);
        }
        finally
        {
            if (!IsDisposed)
            {
                LockSettings(false);
                pick.Enabled = pin.Enabled = true;
                reset.Enabled = !String.IsNullOrEmpty(folder);
            }
        }
    }
}
}
