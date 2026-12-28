using System;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Drawing.Drawing2D;
namespace Flexy
{
[StructLayout(LayoutKind.Sequential)]
struct Memory
{
    public uint Length, Load;
    public long Total, Free, Page, PageFree, Virtual, VirtualFree, Extra;
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GlobalMemoryStatusEx(ref Memory m);
    public static Memory Get()
    {
        var m = new Memory { Length = (uint)Marshal.SizeOf(typeof(Memory)) };
        if (!GlobalMemoryStatusEx(ref m))
            throw new System.ComponentModel.Win32Exception();
        return m;
    }
}
class Cpu
{
    [DllImport("kernel32.dll")]
    static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    long idle, total;
    public double Next()
    {
        long i, k, u;
        if (!GetSystemTimes(out i, out k, out u))
            return -1;
        long t = k + u;
        double r = total == 0 || t <= total ? -1 : 100.0 * (1.0 - (i - idle) / (double)(t - total));
        idle = i;
        total = t;
        return r;
    }
}
class History
{
    public Queue<double> Values = new Queue<double>();
    public void Add(double n)
    {
        if (n < 0)
            return;
        Values.Enqueue(n);
        if (Values.Count > 60)
            Values.Dequeue();
    }
    public void Chart(Graphics g, int x, int y, int w, int h, Color color, double max = 100)
    {
        using (var pen = new Pen(UI.Edge)) for (int i = 1; i <= 4; i++)
            g.DrawLine(pen, x, y + h * i / 4, x + w, y + h * i / 4);
        if (Values.Count < 2)
            return;
        var points = Values
                         .Select((v, i) => new PointF(x + w * (60 - Values.Count + i) / 59f,
                                                      y + h - (float)(Math.Max(0, Math.Min(1, v / max)) * h)))
                         .ToArray();
        using (var grad = new LinearGradientBrush(new Rectangle(x, y, w, h), Color.FromArgb(115, color),
                                                  Color.FromArgb(5, color), 90f))
            g.FillPolygon(
                grad,
                points.Concat(new[] { new PointF(x + w, y + h), new PointF(points[0].X, y + h) }).ToArray());
        using (var pen = new Pen(color, 2)) g.DrawLines(pen, points);
    }
}
}
