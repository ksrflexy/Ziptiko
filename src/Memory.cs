using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using static Flexy.Core;
namespace Flexy
{
class Candidate
{
    public int Pid;
    public long Start;
    public string FilePath, Name, Title;
    public long Bytes;
    static readonly string[] Reserved = { "explorer",
                                          "dwm",
                                          "sihost",
                                          "taskmgr",
                                          "shellexperiencehost",
                                          "startmenuexperiencehost",
                                          "searchhost",
                                          "winlogon",
                                          "csrss",
                                          "lsass",
                                          "services",
                                          "svchost",
                                          "fontdrvhost",
                                          "applicationframehost" };
    public static Candidate Inspect(Process p, int session)
    {
        if (p.SessionId != session || p.MainWindowHandle == IntPtr.Zero ||
            String.IsNullOrWhiteSpace(p.MainWindowTitle) ||
            Reserved.Contains(p.ProcessName.ToLowerInvariant()))
            return null;
        var file = p.MainModule.FileName;
        if (String.IsNullOrEmpty(file) ||
            file.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows) + @"\",
                            StringComparison.OrdinalIgnoreCase) ||
            file.IndexOf(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase) >= 0)
            return null;
        return new Candidate { Pid = p.Id,           Start = p.StartTime.ToFileTimeUtc(),
                               FilePath = file,      Title = p.MainWindowTitle,
                               Name = p.ProcessName, Bytes = p.WorkingSet64 };
    }
}
class Tool : Frame
{
    public const string Id = "Memory", Tint = "A7ED90";
    Rows list;
    Pad header;
    Memory current;
    History history = new History();
    HashSet<string> keep;
    int session, pid;
    Chip close, protect;
    Label tip;
    public Tool()
        : base(T("Bellek kullanımını incele   /   Yalnızca kendi oturumundaki görünür uygulamalar",
                 "Inspect memory   /   Visible applications in your session only"))
    {
        using (var p = Process.GetCurrentProcess())
        {
            session = p.SessionId;
            pid = p.Id;
        }
        keep = new HashSet<string>(Read("keep").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries),
                                   StringComparer.OrdinalIgnoreCase);
        header = P(26, 104, 884, 111, Draw);
        list = Add(new Rows(), 26, 230, 580, 324);
        P(624, 230, 286, 324, g => UI.Fill(g, UI.Panel, 0, 0, 285, 323));
        tip = L("", 640, 248, 252, 66, 15, true);
        tip.BackColor = UI.Panel;
        tip.BringToFront();
        close = B(T("Kapatma isteği gönder", "Request close"), 640, 329, 252, Request, true);
        close.BringToFront();
        protect = B("", 640, 378, 252, Toggle);
        protect.BringToFront();
        B(T("Listeyi yenile", "Refresh list"), 640, 427, 252, RefreshList).BringToFront();
        var l = L(T("Kaydedilmemiş işleri önce kaydet.\nZorla sonlandırma yapılmaz.",
                    "Save unsaved work first.\nNo forced termination."),
                  640, 480, 252, 52, 13);
        l.BackColor = UI.Panel;
        l.BringToFront();
        Status.Text = T("Sıralama pencere işleminin çalışma kümesine göredir. Alt süreçler hariçtir.",
                        "Sorted by window process working set. Child processes excluded.");
        list.SelectedIndexChanged += (s, e) => Selected();
        Shown += (s, e) =>
        {
            UpdateRam();
            RefreshList();
            Every(this, 1500, UpdateRam);
        };
    }
    void Draw(Graphics g)
    {
        UI.Fill(g, UI.Panel, 0, 0, 883, 110);
        UI.Text(g, "RAM", 18, 12, 130, 23, UI.Dim, 14, true);
        UI.Text(g, current.Load + "%", 17, 32, 136, 62, UI.Ink, 38, true);
        UI.Text(g, Core.Size(current.Total - current.Free) + " / " + Core.Size(current.Total), 150, 22, 292,
                34, UI.Ink, 20, true);
        UI.Text(g, Core.Size(current.Free) + T(" kullanılabilir", " available"), 151, 56, 286, 30, UI.Dim,
                15);
        history.Chart(g, 466, 10, 397, 82, UI.Accent);
    }
    void UpdateRam()
    {
        current = Memory.Get();
        history.Add(current.Load);
        header.Invalidate();
    }
    Candidate Choice
    {
        get {
            return list.Current == null ? null : list.Current.Data as Candidate;
        }
    }
    void Selected()
    {
        var item = Choice;
        bool pinned = item != null && keep.Contains(item.FilePath);
        close.Enabled = item != null && !pinned;
        protect.Enabled = item != null;
        protect.Text =
            pinned ? T("Korumayı kaldır", "Unprotect") : T("Kapatmaya karşı koru", "Protect from close");
        tip.Text = item == null ? T("Uygulama seç", "Select an application")
                                : item.Name + "\nPID " + item.Pid + "   /   " + Core.Size(item.Bytes);
    }
    void Toggle()
    {
        var c = Choice;
        if (c == null)
            return;
        if (!keep.Add(c.FilePath))
            keep.Remove(c.FilePath);
        Save("keep", String.Join("\n", keep));
        RefreshList();
    }
    void RefreshList()
    {
        var old = Choice;
        var data = new List<Candidate>();
        foreach (var p in Process.GetProcesses())
            using (p)
            {
                try
                {
                    if (p.Id != pid)
                    {
                        var info = Candidate.Inspect(p, session);
                        if (info != null)
                            data.Add(info);
                    }
                }
                catch
                {
                }
            }
        list.Set(data.OrderByDescending(c => c.Bytes)
                     .Select(c => new Row(c.Name + (keep.Contains(c.FilePath)
                                                        ? T("    • korumalı", "    • protected")
                                                        : ""),
                                          c.Title, Core.Size(c.Bytes), c)));
        if (old == null)
            list.ClearSelected();
        else
            list.SelectedIndex =
                list.Items.Cast<Row>().ToList().FindIndex(r => ((Candidate)r.Data).Pid == old.Pid);
        Selected();
    }
    void Request()
    {
        var c = Choice;
        if (c == null || keep.Contains(c.FilePath))
            return;
        if (!Ask(c.Name + "  •  " + c.Title + "\n" + c.FilePath + "\n\n" +
                 T("Uygulama ve bağlı sekmeler kapanabilir. Çalışmalarını kaydettin mi?",
                   "The app and its tabs may close. Have you saved your work?")))
            return;
        using (var process = Process.GetProcessById(c.Pid))
        {
            var now = Candidate.Inspect(process, session);
            if (now == null || now.Start != c.Start || now.FilePath != c.FilePath || now.Title != c.Title ||
                keep.Contains(now.FilePath) || !process.CloseMainWindow())
            {
                Warn(T("Pencere değişti veya istek kabul edilmedi.", "Window changed or request declined."));
                RefreshList();
                return;
            }
        }
        long before = current.Free;
        Status.Text = T("İstek iletildi. Uygulamanın onay penceresini kontrol et.",
                        "Request sent. Check the application for a save prompt.");
        TaskDelay(before);
    }
    async void TaskDelay(long before)
    {
        await System.Threading.Tasks.Task.Delay(4500);
        if (IsDisposed)
            return;
        UpdateRam();
        RefreshList();
        Status.Text = T("Sistem genelinde boş bellek değişimi: ", "System-wide available memory change: ") +
                      (current.Free >= before ? "+" : "-") + Core.Size(Math.Abs(current.Free - before)) +
                      T(" • Diğer işlemler de etkiler.", " • Other processes contribute.");
    }
}
}
