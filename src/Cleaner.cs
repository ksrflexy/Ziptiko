using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Drawing;
using static Flexy.Core;
namespace Flexy
{
static class Review
{
    public static string Temp = Path.GetTempPath(), Vault = Path.Combine(Dir, "Review");
    public static bool Stale(Entry e)
    {
        var ext = Path.GetExtension(e.Path);
        return (ext.Equals(".tmp", StringComparison.OrdinalIgnoreCase) ||
                ext.Equals(".log", StringComparison.OrdinalIgnoreCase)) &&
               e.Utc < DateTime.UtcNow.AddDays(-7) && e.Bytes > 0 && Scan.Under(e.Path, Temp) &&
               !Scan.Under(e.Path, Vault);
    }
    public static bool Valid(Entry e)
    {
        var f = new FileInfo(e.Path);
        return f.Exists &&
               (f.Attributes &
                (FileAttributes.ReparsePoint | FileAttributes.System | FileAttributes.ReadOnly)) == 0 &&
               f.Length == e.Bytes && f.LastWriteTimeUtc == e.Utc && Scan.Plain(f.DirectoryName);
    }
    public static void Move(Entry e)
    {
        if (!Stale(e) || !Valid(e))
            throw new IOException();
        Directory.CreateDirectory(Vault);
        if (!Scan.Plain(Vault))
            throw new IOException();
        var id = Path.Combine(Vault, Guid.NewGuid().ToString("N"));
        File.WriteAllText(id + ".path", e.Path);
        try
        {
            File.Move(e.Path, id + ".item");
        }
        catch
        {
            File.Delete(id + ".path");
            throw;
        }
    }
    // Permanent removal is restricted to application-generated vault entries.
    public static void Purge(Entry item)
    {
        Guid id;
        if (!Valid(item) ||
            !String.Equals(Path.GetDirectoryName(item.Path), Vault, StringComparison.OrdinalIgnoreCase) ||
            Path.GetExtension(item.Path) != ".item" ||
            !Guid.TryParseExact(Path.GetFileNameWithoutExtension(item.Path), "N", out id))
            throw new IOException();
        string meta = Path.ChangeExtension(item.Path, ".path");
        if ((File.GetAttributes(meta) & FileAttributes.ReparsePoint) != 0 ||
            !UnderTemp(File.ReadAllText(meta)))
            throw new IOException();
        File.Delete(item.Path);
        File.Delete(meta);
    }
    static bool UnderTemp(string path)
    {
        return Scan.Local(path) && Scan.Under(path, Temp) && !Scan.Under(path, Vault) &&
               new[] { ".tmp", ".log" }.Contains(Path.GetExtension(path).ToLowerInvariant());
    }
    public static void Restore(string item)
    {
        var meta = Path.ChangeExtension(item, ".path");
        string path = File.ReadAllText(meta);
        if (!UnderTemp(path) || !Scan.Under(item, Vault) || !Scan.Plain(Vault) ||
            !Scan.Plain(Path.GetDirectoryName(path)) ||
            (File.GetAttributes(item) & FileAttributes.ReparsePoint) != 0 ||
            !new[] { ".tmp", ".log" }.Contains(Path.GetExtension(path).ToLowerInvariant()))
            throw new IOException();
        File.Move(item, path);
        File.Delete(meta);
    }
    public static IEnumerable<Entry[]> Matches(IEnumerable<Entry> candidates, CancellationToken token)
    {
        foreach (var bucket in candidates.Where(f => f.Bytes > 0)
                     .GroupBy(f => f.Bytes)
                     .Where(g => g.Count() > 1))
        {
            var byHash = new Dictionary<string, List<Entry>>();
            foreach (var f in bucket)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    if (!Scan.Plain(Path.GetDirectoryName(f.Path)) ||
                        (File.GetAttributes(f.Path) & FileAttributes.ReparsePoint) != 0)
                        continue;
                    using (var stream = File.Open(f.Path, FileMode.Open, FileAccess.Read,
                                                  FileShare.Read)) using (var hash = SHA256.Create())
                    {
                        byte[] buf = new byte[131072];
                        int n;
                        while ((n = stream.Read(buf, 0, buf.Length)) != 0)
                        {
                            token.ThrowIfCancellationRequested();
                            hash.TransformBlock(buf, 0, n, buf, 0);
                        }
                        hash.TransformFinalBlock(buf, 0, 0);
                        var key = Convert.ToBase64String(hash.Hash);
                        if (!byHash.ContainsKey(key))
                            byHash[key] = new List<Entry>();
                        byHash[key].Add(f);
                    }
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
            foreach (var group in byHash.Values.Where(g => g.Count > 1))
                yield return group.ToArray();
        }
    }
}
class Tool : Frame
{
    public const string Id = "Cleaner", Tint = "78E7C5";
    Rows rows;
    Chip move, temp, dup, restore, stop;
    CancellationTokenSource cancel;
    string caption = "";
    bool duplicate, heldView;
    public Tool()
        : base(T("Geçici dosya inceleme ve kopya bulma", "Temporary file review and duplicate finder"))
    {
        temp = B(T("Geçici tara", "Scan temp"), 26, 105, 153, () => Start(false), true);
        dup = B(T("Kopyaları bul", "Find duplicates"), 189, 105, 166, () => Start(true));
        restore = B(T("Geri yükle", "Restore held"), 365, 105, 147, Restore);
        B(T("Bekletme alanı", "View held"), 522, 105, 170, ShowHeld);
        B(T("Depolama", "Storage"), 701, 105, 108, () => Open("ms-settings:storagesense"));
        stop = B(T("Durdur", "Stop"), 815, 105, 95,
                 () =>
                 {
                     if (cancel != null)
                         cancel.Cancel();
                 });
        stop.Enabled = false;
        caption = T("7 günden eski .tmp ve .log dosyalarını incele.",
                    "Review .tmp and .log files older than seven days.");
        P(26, 158, 884, 54,
          g =>
          {
              UI.Fill(g, UI.Active, 0, 0, 883, 53);
              UI.Text(g, caption, 14, 5, 852, 44, UI.Ink, 16, true);
          });
        rows = Add(new Rows { SelectionMode = SelectionMode.MultiExtended }, 26, 223, 884, 270);
        rows.DoubleClick += (s, e) =>
        {
            if (rows.Current != null)
                Reveal(((Entry)rows.Current.Data).Path);
        };
        move = B(T("Seçilenleri beklet", "Hold selected"), 695, 505, 215, Hold, false);
        move.Enabled = false;
        L(T("Ctrl / Shift ile seç. Çift tıkla ve konumunu aç. Kopya taraması salt okunur.",
            "Ctrl / Shift to select. Double-click to reveal. Duplicate scan is read-only."),
          26, 508, 665, 32);
        Status.Text = T("Bekletme geri alınabilir. Yalnızca bekletme alanından onaylı kalıcı silme yer açar.",
                        "Holding is reversible. Only confirmed permanent deletion from holding frees space.");
        FormClosed += (s, e) =>
        {
            if (cancel != null)
                cancel.Cancel();
        };
    }
    void SetCaption(string text)
    {
        caption = text;
        Invalidate(true);
    }
    async void Start(bool copies)
    {
        if (cancel != null)
            return;
        string dir = copies ? Folder() : Review.Temp;
        if (dir == null)
            return;
        heldView = false;
        move.Text = T("Seçilenleri beklet", "Hold selected");
        duplicate = copies;
        rows.Items.Clear();
        move.Enabled = temp.Enabled = dup.Enabled = restore.Enabled = false;
        LockSettings(true);
        stop.Enabled = true;
        cancel = new CancellationTokenSource();
        var token = cancel.Token;
        var found = new List<Row>();
        long bytes = 0;
        var scanner = new Scan();
        SetCaption(T("Taranıyor…", "Scanning…"));
        try
        {
            await Task.Run(
                () =>
                {
                    var all = new List<Entry>();
                    scanner.Walk(dir, token,
                                 e =>
                                 {
                                     if (copies || Review.Stale(e))
                                         all.Add(e);
                                 },
                                 100000);
                    if (copies)
                    {
                        Put(this, () => SetCaption(T("Aynı boyuttaki dosyalar SHA-256 ile karşılaştırılıyor…",
                                                     "Comparing same-size files with SHA-256…")));
                        int group = 0;
                        foreach (var set in Review.Matches(all, token))
                        {
                            group++;
                            bytes += set[0].Bytes * (set.Length - 1);
                            foreach (var e in set)
                                found.Add(new Row("#" + group + "   " + Path.GetFileName(e.Path), e.Path,
                                                  Core.Size(e.Bytes), e));
                            if (found.Count >= 5000)
                                break;
                        }
                    }
                    else
                        foreach (var e in all.OrderByDescending(x => x.Bytes).Take(5000))
                        {
                            bytes += e.Bytes;
                            found.Add(new Row(Path.GetFileName(e.Path), e.Path, Core.Size(e.Bytes), e));
                        }
                });
            token.ThrowIfCancellationRequested();
            if (IsDisposed)
                return;
            rows.Set(found);
            rows.ClearSelected();
            SetCaption(found.Count + T(" sonuç   /   ", " results   /   ") + Core.Size(bytes) +
                       (copies ? T(" fazladan kopya", " extra copies") : T(" incelenebilir", " to review")) +
                       "    •    " + scanner.Skipped + T(" atlandı", " skipped") +
                       ((scanner.Count >= 100000 || found.Count >= 5000)
                            ? T(" • kısmi liste", " • partial list")
                            : ""));
            move.Enabled = !duplicate && found.Count > 0;
        }
        catch (OperationCanceledException)
        {
            SetCaption(T("Durduruldu", "Cancelled"));
        }
        catch (Exception e)
        {
            SetCaption(e.Message);
        }
        finally
        {
            cancel.Dispose();
            cancel = null;
            if (!IsDisposed)
            {
                stop.Enabled = false;
                temp.Enabled = dup.Enabled = restore.Enabled = true;
                LockSettings(false);
            }
        }
    }
    void ShowHeld()
    {
        if (cancel != null)
            return;
        var held = new List<Row>();
        if (Directory.Exists(Review.Vault) && Scan.Plain(Review.Vault))
        {
            foreach (var file in Directory.GetFiles(Review.Vault, "*.item"))
                try
                {
                    var e = new Entry(new FileInfo(file));
                    string original = File.ReadAllText(Path.ChangeExtension(file, ".path"));
                    if (Review.Valid(e) && Scan.Under(original, Review.Temp))
                        held.Add(new Row(Path.GetFileName(original), original, Core.Size(e.Bytes), e));
                }
                catch
                {
                }
        }
        rows.Set(held);
        rows.ClearSelected();
        heldView = true;
        move.Enabled = held.Count > 0;
        move.Text = T("Kalıcı sil…", "Delete permanently…");
        SetCaption(T("Bekletilenler   /   ", "Held files   /   ") + held.Count + "     •     " +
                   Core.Size(held.Sum(r => ((Entry)r.Data).Bytes)) +
                   T("   /   Geri yükle tümünü geri alır", "   /   Restore returns all held files"));
    }
    void Purge(Row[] pick)
    {
        if (pick.Length == 0)
            return;
        string preview =
            String.Join("\n", pick.Take(5).Select(r => r.Title)) + (pick.Length > 5 ? "\n…" : "");
        if (!Ask(preview + "\n\n" + pick.Length +
                 T(" bekletilen dosya kalıcı olarak silinecek. Bu işlem geri alınamaz. Devam?",
                   " held files will be permanently deleted. This cannot be undone. Continue?")))
            return;
        foreach (var row in pick)
            try
            {
                Review.Purge((Entry)row.Data);
            }
            catch
            {
            }
        ShowHeld();
    }
    void Hold()
    {
        var pick = rows.SelectedItems.Cast<Row>().ToArray();
        if (heldView)
        {
            Purge(pick);
            return;
        }
        if (duplicate || pick.Length == 0 ||
            !Ask(pick.Length + T(" dosya bekletme klasörüne taşınsın mı? Kullanılan dosyaları taşıma.",
                                 " files will move into holding. Continue only if they are unused.")))
            return;
        int done = 0;
        foreach (var row in pick)
            try
            {
                Review.Move((Entry)row.Data);
                rows.Items.Remove(row);
                done++;
            }
            catch
            {
            }
        rows.ClearSelected();
        SetCaption(done + " / " + pick.Length +
                   T(" taşındı. Geri yükleme için .path kayıtlarını sakla.",
                     " moved. Keep .path records for restore."));
    }
    void Restore()
    {
        var files =
            Directory.Exists(Review.Vault) ? Directory.GetFiles(Review.Vault, "*.item") : new string[0];
        if (files.Length == 0)
        {
            SetCaption(T("Bekletilen dosya yok.", "Nothing held."));
            return;
        }
        if (!Ask(files.Length + T(" dosya özgün konumuna geri yüklensin mi?",
                                  " files to restore to original locations. Continue?")))
            return;
        int n = 0;
        foreach (var item in files)
            try
            {
                Review.Restore(item);
                n++;
            }
            catch
            {
            }
        if (heldView)
            ShowHeld();
        SetCaption(n + " / " + files.Length +
                   T(" geri yüklendi. Çakışan yollar atlanır.", " restored. Conflicting paths skipped."));
    }
}
}
