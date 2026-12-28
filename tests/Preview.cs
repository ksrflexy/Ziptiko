// Deterministic presentation fixtures, built separately. Does not ship in the Windows binaries.
using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
namespace Flexy
{
class Preview
{
    static BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static Tool t;
    static T Get<T>(string field) { return (T) typeof(Tool).GetField(field, flags).GetValue(t); }
    static void Set(string field, object value) { typeof(Tool).GetField(field, flags).SetValue(t, value); }
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Core.English = false;
        Core.Light = false;
        t = new Tool();
#if Connect
        var networks = Get<ComboBox>("adapter");
        networks.Items.Add("192.168.1.42");
        networks.SelectedIndex = 0;
        Set("caption", "Aktarılıyor");
        Set("detail", "Tasarım.zip    /    315 MB / 420 MB");
        Set("fraction", 0.75);
        Get<TextBox>("target").Text = "192.168.1.17:49152 / Örnek davet";
        Get<Chip>("cancel").Enabled = true;
        t.Status.Text = "Örnek aktarım   •   Gerçek bir bağlantı kurulmamıştır.";
#elif ApiStudio
        t.Show();
        Application.DoEvents();
        Get<TextBox>("url").Text = "http://localhost:5000/api/projects";
        Get<ComboBox>("method").SelectedIndex = 1;
        Get<TextBox>("body").Text =
            Api.Pretty(@"{""project"":""Flexy Desktop"",""language"":""C#"",""platform"":""Windows""}");
        Get<TextBox>("headers").Name = "skip";
        Set("reply",
            new Reply { Label = "201 Created",
                        Text = Api.Pretty(
                            @"{""id"":42,""project"":""Flexy " +
                            @"Desktop"",""saved"":true,""tools"":[""Monitor"",""Connect"",""API Studio""]}"),
                        Ms = 38, Bytes = 96 });
        typeof(Tool).GetMethod("ShowOutput", flags).Invoke(t, new object[] { false });
        t.Status.Text = "Örnek istek ve yanıt   •   Demo verileri";
        Application.DoEvents();
#elif Monitor
        double[] data = { 27, 61, 48, 44000000, 14300000, 840000 };
        Set("values", data);
        var a = Get<History[]>("graphs");
        Set("mem", new Memory { Total = 17179869184L, Free = 6700148982L });
        var rng = new Random(77);
        for (int i = 0; i < 6; i++)
            for (int j = 0; j < 60; j++)
                a[i].Add(data[i] * (1 + (rng.NextDouble() - .5) * (i == 1 ? .04 : .77) +
                                    Math.Sin(j * .27 + i) * (i == 1 ? .06 : .32)));
        t.Controls.OfType<Label>().First(l => l.Text.Contains(Environment.MachineName)).Text =
            "FLEXY   /   12 mantıksal işlemci";
        t.Status.Text = "Örnek veriler     •     60 saniyelik görünüm";
#elif Space
        var node = new Node(@"C:\Stüdyo") { Count = 1582 };
        var labels = new[] { "Proje arşivi", "Videolar", "Fotoğraflar", "Kaynak kod",
                             "Müzik",        "Belgeler", "Tasarım",     "Dışa aktarma" };
        int[] sizes = { 52, 33, 15, 13, 9, 8, 5, 4 };
        for (int i = 0; i < labels.Length; i++)
        {
            long n = sizes[i] * 1000000000L;
            node.Children[labels[i]] = new Node(labels[i], node) { Bytes = n };
            node.Bytes += n;
        }
        typeof(Tool).GetMethod("ShowNode", flags).Invoke(t, new object[] { node });
        Get<Rows>("list").Set(new[] { "Yedek.zip", "Sahne_04.mp4", "Portfolyo.psd", "Konser.mov",
                                      "Arayüz.fig", "Fotoğraflar.zip", "Kayıt.wav" }
                                  .Select((s, i) => new Row(s, @"C:\Stüdyo\" + labels[i],
                                                            Core.Size((long)(19000000000.0 / (i + 1))))));
        t.Status.Text = "Örnek dosyalar    •    Alt klasörler için bir kutuya tıkla.";
#elif Memory
        var h = Get<History>("history");
        for (int i = 0; i < 60; i++)
            h.Add(44 + 15 * Math.Sin(i * .08) + i * .43);
        Set("current", new Memory { Total = 17179869184L, Free = 7902739824L, Load = 54 });
        Get<Rows>("list").Set(
            new[] { "Studio", "Kod editörü", "Dosyalar", "Fotoğraf", "Müzik", "Takvim" }.Select(
                (s, i) => new Row(
                    s, "Örnek pencere   /   " + s, Core.Size(1700000000 / (i + 1)),
                    new Candidate { Name = s, Pid = 3410 + i, FilePath = s, Bytes = 1700000000 / (i + 1) })));
        t.Status.Text = "Örnek veriler     •     Bellek kullanımı";
#endif
        using (var img = new Bitmap(t.ClientSize.Width, t.ClientSize.Height))
        {
            t.CreateControl();
            foreach (Control c in t.Controls)
                c.CreateControl();
            using (var g = Graphics.FromImage(img))
            {
                g.Clear(t.BackColor);
                foreach (Control c in t.Controls.Cast<Control>().Where(c => !c.Name.Equals("skip")).Reverse())
                {
                    using (var temp = new Bitmap(c.Width, c.Height))
                    {
                        c.DrawToBitmap(temp, new Rectangle(0, 0, c.Width, c.Height));
                        g.DrawImageUnscaled(temp, c.Left, c.Top);
                    }
                }
            }
            img.Save("Flexy/docs/" + Tool.Id + ".png", ImageFormat.Png);
        }
        t.Dispose();
    }
}
}
