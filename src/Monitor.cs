using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Management;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using static Flexy.Core;
namespace Flexy
{
class Tool : Frame
{
    public const string Id = "Monitor", Tint = "72D5FF";
    readonly Cpu cpu = new Cpu();
    readonly History[] graphs = Enumerable.Range(0, 6).Select(i => new History()).ToArray();
    readonly double[] values = { -1, -1, -1, -1, -1, -1 };
    readonly string[] captions = { "CPU",
                                   "RAM",
                                   "GPU  /  3D",
                                   T("Disk trafiği", "Disk I/O"),
                                   T("İndirme", "Download"),
                                   T("Yükleme", "Upload") };
    readonly Color[] palette =
        new[] { "72D5FF", "ACEE88", "B9A7FF", "FFA986", "5EDBC9", "FF89AF" }.Select(UI.Hex).ToArray();
    Queue<string> log = new Queue<string>();
    readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    long down, up;
    double lastTime;
    Memory mem;
    bool paused, pending;
    Pad board;
    Chip toggle;
    double temp = -1;
    int samples;
    public Tool()
        : base(T("Canlı performans    /    Son 60 örnek", "Live performance    /    Last 60 samples"))
    {
        L(Environment.MachineName + "    /    " + Environment.ProcessorCount +
              T(" mantıksal işlemci", " logical CPUs"),
          26, 108, 560, 32, 16, true);
        toggle = B(T("Durdur", "Pause"), 636, 104, 128,
                   () =>
                   {
                       paused = !paused;
                       toggle.Text = paused ? T("Sürdür", "Resume") : T("Durdur", "Pause");
                       lastTime = 0;
                       cpu.Next();
                   });
        B(T("CSV kaydet", "Save CSV"), 776, 104, 134, Export, true);
        board = P(26, 153, 884, 397, Draw);
        Status.Text = T("Donanım sayaçları bekleniyor…", "Waiting for hardware counters…");
        Shown += (s, e) =>
        {
            Tick();
            Every(this, 1000, Tick);
        };
    }
    void Draw(Graphics g)
    {
        for (int i = 0; i < 6; i++)
        {
            int x = i % 3 * 299, y = i / 3 * 201;
            UI.Fill(g, UI.Panel, x, y, 286, 190);
            UI.Fill(g, palette[i], x + 16, y + 19, 10, 10, 5);
            UI.Text(g, captions[i], x + 35, y + 8, 225, 32, UI.Dim, 14, true);
            string value =
                values[i] < 0 ? "—"
                              : (i < 3 ? values[i].ToString("0") + "%" : Core.Size((long)values[i]) + "/s");
            UI.Text(g, value, x + 13, y + 33, 256, 46, UI.Ink, 29, true);
            string sub = i == 1   ? Core.Size(mem.Total - mem.Free) + " / " + Core.Size(mem.Total)
                         : i == 2 ? T("En yoğun 3D motoru", "Busiest 3D engine")
                         : i == 3 ? T("Okuma + yazma", "Reads + writes")
                         : i > 3  ? T("Etkin bağdaştırıcılar", "Active interfaces")
                                  : T("İşlemci yükü", "Processor load");
            UI.Text(g, sub, x + 16, y + 78, 255, 22, UI.Dim, 13);
            graphs[i].Chart(g, x + 16, y + 109, 254, 63, palette[i],
                            i < 3 ? 100 : Math.Max(1024, graphs[i].Values.DefaultIfEmpty(0).Max() * 1.1));
        }
    }
    static double Query(string scope, string sql, string key, bool gpu = false)
    {
        try
        {
            using (var q = new ManagementObjectSearcher(scope, sql)) using (var rows = q.Get())
            {
                Dictionary<string, double> totals = new Dictionary<string, double>();
                foreach (ManagementObject row in rows)
                    using (row)
                    {
                        if (!gpu)
                            return Convert.ToDouble(row[key]);
                        string name = row["Name"].ToString();
                        int pos = name.IndexOf("luid_", StringComparison.OrdinalIgnoreCase);
                        if (pos < 0)
                            continue;
                        string id = name.Substring(pos);
                        if (!totals.ContainsKey(id))
                            totals[id] = 0;
                        totals[id] += Convert.ToDouble(row[key]);
                    }
                return totals.Count > 0 ? Math.Min(100, totals.Values.Max()) : -1;
            }
        }
        catch
        {
            return -1;
        }
    }
    async void Poll(bool thermal)
    {
        pending = true;
        try
        {
            var data = await Task.Run(() => new[] {
                Query(
                    @"root\CIMV2",
                    "SELECT Name,UtilizationPercentage FROM " +
                    "Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine WHERE Name LIKE '%engtype_3D'",
                    "UtilizationPercentage", true),
                Query(@"root\CIMV2",
                      "SELECT DiskBytesPersec FROM Win32_PerfFormattedData_PerfDisk_PhysicalDisk WHERE " +
                      "Name='_Total'",
                      "DiskBytesPersec"),
                thermal ? Query(@"root\WMI", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature",
                                "CurrentTemperature")
                        : temp
            });
            if (!paused)
            {
                values[2] = data[0];
                values[3] = data[1];
                temp = data[2];
            }
        }
        finally
        {
            pending = false;
        }
    }
    void Tick()
    {
        if (paused)
            return;
        mem = Memory.Get();
        values[0] = cpu.Next();
        values[1] = mem.Load;
        try
        {
            long rx = 0, tx = 0;
            double t = clock.Elapsed.TotalSeconds;
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces().Where(
                         i => i.OperationalStatus == OperationalStatus.Up &&
                              i.NetworkInterfaceType != NetworkInterfaceType.Loopback))
            {
                var s = n.GetIPStatistics();
                rx += s.BytesReceived;
                tx += s.BytesSent;
            }
            values[4] = lastTime == 0 ? -1 : Math.Max(0, (rx - down) / Math.Max(.01, t - lastTime));
            values[5] = lastTime == 0 ? -1 : Math.Max(0, (tx - up) / Math.Max(.01, t - lastTime));
            down = rx;
            up = tx;
            lastTime = t;
        }
        catch
        {
            values[4] = values[5] = -1;
            lastTime = 0;
        }
        if (!pending && samples % 3 == 0)
            Poll(samples % 30 == 0);
        samples++;
        for (int i = 0; i < 6; i++)
            graphs[i].Add(values[i]);
        string thermal = temp > 2000 && temp < 4200 ? (temp / 10 - 273.15).ToString("0.0") + " °C" : "—";
        Status.Text = DateTime.Now.ToString("HH:mm:ss") + "     •     ACPI " +
                      T("ısı bölgesi", "thermal zone") + ": " + thermal + "     •     " +
                      T("— veri yok    /    GPU ve disk ~3 sn", "— unavailable    /    GPU and disk ~3s");
        log.Enqueue(
            DateTime.UtcNow.ToString("o") + "," +
            String.Join(",", values.Select(v => v < 0 ? ""
                                                      : v.ToString("0.00", System.Globalization.CultureInfo
                                                                               .InvariantCulture))));
        if (log.Count > 3600)
            log.Dequeue();
        board.Invalidate();
    }
    void Export()
    {
        using (var d = new SaveFileDialog { Filter = "CSV|*.csv",
                                            FileName = "Flexy-Monitor.csv" }) if (d.ShowDialog() ==
                                                                                  DialogResult.OK)
            File.WriteAllLines(d.FileName,
                               new[] { "utc,cpu_pct,ram_pct,gpu3d_pct,disk_Bps,rx_Bps,tx_Bps" }.Concat(log));
    }
}
}
