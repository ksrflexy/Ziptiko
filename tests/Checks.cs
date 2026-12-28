// Standalone tests. No access to the current Windows profile's real temp files.
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Drawing;
using System.Collections.Generic;
namespace Flexy
{
class Checks
{
    static int count;
    static void Check(bool ok, string label)
    {
        if (!ok)
            throw new Exception(label);
        Console.WriteLine("PASS " + label);
        count++;
    }
    static void Main()
    {
        string root = Path.Combine(Path.GetTempPath(), "flexy-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Check(Core.Size(1024).Contains("KB"), "binary units");
            Check(Core.Csv("=cmd").StartsWith("\"'"), "csv formula escape");
#if Cleaner || Space || Launcher
            var nested = Directory.CreateDirectory(Path.Combine(root, "nested")).FullName;
            var file = Path.Combine(nested, "data.tmp");
            File.WriteAllText(file, "ABC");
            var file2 = Path.Combine(root, "two.log");
            File.WriteAllText(file2, "ABC");
            var file3 = Path.Combine(root, "three.tmp");
            File.WriteAllText(file3, "BCD");
            var s = new Scan();
            var files = new List<Entry>();
            s.Walk(root, CancellationToken.None, files.Add);
            Check(files.Count == 3, "recursive walk");
            Check(!Scan.Under(root + "suffix", root), "directory boundary");
            var limited = new Scan();
            limited.Walk(root, CancellationToken.None,
                         e =>
                         {},
                         1);
            Check(limited.Count == 1, "walk bound");
            bool cancelled = false;
            try
            {
                new Scan().Walk(root, new CancellationToken(true),
                                e =>
                                {});
            }
            catch (OperationCanceledException)
            {
                cancelled = true;
            }
            Check(cancelled, "cancel walk");
#endif
#if Cleaner
            Review.Temp = root;
            Review.Vault = Path.Combine(root, "holding");
            Check(Review.Matches(files, CancellationToken.None).Single().Length == 2,
                  "ignore nonidentical same-size file");
            Check(!Review.Stale(new Entry(new FileInfo(file))), "fresh file excluded");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddDays(-10));
            var old = new Entry(new FileInfo(file));
            Check(Review.Stale(old), "stale candidate");
            File.AppendAllText(file, "D");
            Check(!Review.Valid(old), "changes detected");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddDays(-10));
            Review.Move(new Entry(new FileInfo(file)));
            var held = Directory.GetFiles(Review.Vault, "*.item").Single();
            Check(!File.Exists(file), "held");
            File.WriteAllText(file, "new");
            bool conflict = false;
            try
            {
                Review.Restore(held);
            }
            catch (IOException)
            {
                conflict = true;
            }
            Check(conflict && File.ReadAllText(file) == "new", "never overwrite on restore");
            File.Delete(file);
            Review.Restore(held);
            Check(File.ReadAllText(file) == "ABCD", "restores original content");
            bool refused = false;
            try
            {
                Review.Purge(new Entry(new FileInfo(file)));
            }
            catch (IOException)
            {
                refused = true;
            }
            Check(refused && File.Exists(file), "reject deletion outside vault");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddDays(-10));
            Review.Move(new Entry(new FileInfo(file)));
            var item = new Entry(new FileInfo(Directory.GetFiles(Review.Vault, "*.item").Single()));
            Review.Purge(item);
            Check(!File.Exists(item.Path) && Directory.GetFiles(Review.Vault).Length == 0,
                  "purge held test file and record only");
#elif Space
            var tree = new Node(root);
            foreach (var entry in files)
                tree.Insert(entry);
            Check(tree.Bytes == 9 && tree.Count == 3, "tree totals");
            Check(tree.Children[nested].Bytes == 3, "child totals");
#elif Launcher
            var it = new Item("İş Takvimi", "test", "app");
            Check(it.Score("is tak") > 0, "Turkish case and accents");
            Check(it.Score("takvimi") < it.Score("is"), "prefix rank");
            Check(it.Score("abc") == 0, "no false match");
#elif Memory || Monitor || Dock
            var history = new History();
            history.Add(-1);
            Check(history.Values.Count == 0, "missing samples");
            for (int i = 0; i < 85; i++)
                history.Add(i);
            Check(history.Values.Count == 60 && history.Values.Peek() == 25, "rolling history");
            using (var b = new Bitmap(240, 120)) using (var g = Graphics.FromImage(b))
            {
                history.Chart(g, 1, 1, 200, 100, UI.Accent);
                Check(b.GetPixel(180, 80).A > 0, "render chart");
            }
#elif Audio
            int volume;
            bool mute;
            Check(Channel.Decode("player\t77\t1", out volume, out mute) && volume == 77 && mute,
                  "profile decode");
            Check(!Channel.Decode("player\t112\t1", out volume, out mute), "volume bounds");
            Check(!Channel.Decode("player\t23\t-", out volume, out mute), "mute bounds");
#endif
            Console.WriteLine(Tool.Id + " / " + count + " checks passed");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
}
