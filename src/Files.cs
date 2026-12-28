using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace Flexy
{
class Entry
{
    public string Path;
    public long Bytes;
    public DateTime Utc;
    public Entry(FileInfo f)
    {
        Path = f.FullName;
        Bytes = f.Length;
        Utc = f.LastWriteTimeUtc;
    }
}
class Scan
{
    public int Skipped, Count;
    public static bool Local(string p)
    {
        return !String.IsNullOrWhiteSpace(p) && Path.IsPathRooted(p) && !p.StartsWith(@"\\") &&
               (Path.DirectorySeparatorChar == '/' ||
                new DriveInfo(Path.GetPathRoot(p)).DriveType != DriveType.Network);
    }
    public static bool Plain(string p)
    {
        try
        {
            for (var d = new DirectoryInfo(p); d != null; d = d.Parent)
                if ((d.Attributes & FileAttributes.ReparsePoint) != 0)
                    return false;
            return true;
        }
        catch
        {
            return false;
        }
    }
    public static bool Under(string p, string dir)
    {
        return Path.GetFullPath(p).StartsWith(Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar) +
                                                  Path.DirectorySeparatorChar,
                                              StringComparison.OrdinalIgnoreCase);
    }
    public void Walk(string root, CancellationToken ct, Action<Entry> file, int limit = Int32.MaxValue)
    {
        if (!Local(root) || !Plain(root))
            throw new IOException(Core.T("Yerel bir klasör seç. Bağlantılar desteklenmiyor.",
                                         "Select a local folder without junctions."));
        var pending = new Stack<DirectoryInfo>();
        pending.Push(new DirectoryInfo(root));
        while (pending.Count > 0 && Count < limit)
        {
            ct.ThrowIfCancellationRequested();
            var d = pending.Pop();
            try
            {
                if ((d.Attributes & FileAttributes.ReparsePoint) != 0)
                {
                    Skipped++;
                    continue;
                }
                foreach (var f in d.EnumerateFileSystemInfos())
                {
                    ct.ThrowIfCancellationRequested();
                    if (Count >= limit)
                        break;
                    try
                    {
                        if ((f.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0)
                        {
                            Skipped++;
                            continue;
                        }
                        if (f is DirectoryInfo)
                            pending.Push((DirectoryInfo)f);
                        else
                        {
                            Count++;
                            file(new Entry((FileInfo)f));
                        }
                    }
                    catch (IOException)
                    {
                        Skipped++;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        Skipped++;
                    }
                }
            }
            catch (IOException)
            {
                Skipped++;
            }
            catch (UnauthorizedAccessException)
            {
                Skipped++;
            }
        }
    }
}
}
