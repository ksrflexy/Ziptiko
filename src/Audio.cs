using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using NAudio.CoreAudioApi;
using static Flexy.Core;
namespace Flexy
{
class Channel
{
    public static bool Decode(string line, out int volume, out bool muted)
    {
        volume = 0;
        muted = false;
        var f = line.Split('\t');
        if (f.Length != 3 || String.IsNullOrWhiteSpace(f[0]) || !int.TryParse(f[1], out volume) ||
            volume < 0 || volume > 100 || (f[2] != "0" && f[2] != "1"))
            return false;
        muted = f[2] == "1";
        return true;
    }
    public MMDevice Device;
    public AudioSessionControl Session;
    public string Key, Name;
    public float Level
    {
        get {
            return Session == null ? Device.AudioEndpointVolume.MasterVolumeLevelScalar
                                   : Session.SimpleAudioVolume.Volume;
        }
        set {
            if (Session == null)
                Device.AudioEndpointVolume.MasterVolumeLevelScalar = value;
            else
                Session.SimpleAudioVolume.Volume = value;
        }
    }
    public bool Muted
    {
        get {
            return Session == null ? Device.AudioEndpointVolume.Mute : Session.SimpleAudioVolume.Mute;
        }
        set {
            if (Session == null)
                Device.AudioEndpointVolume.Mute = value;
            else
                Session.SimpleAudioVolume.Mute = value;
        }
    }
    public float Peak
    {
        get {
            return Session == null ? Device.AudioMeterInformation.MasterPeakValue
                                   : Session.AudioMeterInformation.MasterPeakValue;
        }
    }
}
class Tool : Frame
{
    public const string Id = "Audio", Tint = "FF9DC2";
    MMDeviceEnumerator enumerator;
    MMDevice speaker, mic;
    WasapiCapture capture;
    int ticks;
    Rows list;
    Label endpoint, label;
    TrackBar level;
    Chip mute, test;
    Pad meter;
    double peak, micPeak;
    ComboBox presets;
    List<Channel> channels = new List<Channel>();
    Channel Choice
    {
        get {
            return list.Current == null ? null : (Channel)list.Current.Data;
        }
    }
    public Tool()
        : base(T("Windows ses mikseri   /   Uygulama profilleri", "Windows mixer   /   App volume profiles"))
    {
        endpoint = L(T("Varsayılan çıkış", "Default output"), 26, 106, 495, 36, 16, true);
        B(T("Ses ayarları", "Sound settings"), 548, 105, 190, () => Open("ms-settings:sound"));
        B(T("Yenile", "Refresh"), 748, 105, 162, LoadDevice, true);
        list = Add(new Rows(), 26, 160, 430, 324);
        list.SelectedIndexChanged += (s, e) => Sync();
        label = L("", 480, 158, 428, 32, 18, true);
        level = Add(new TrackBar { Minimum = 0, Maximum = 100, TickStyle = TickStyle.None, AutoSize = false,
                                   LargeChange = 5 },
                    476, 200, 435, 37);
        level.Scroll += (s, e) =>
        {
            var c = Choice;
            if (c != null)
            {
                c.Level = level.Value / 100f;
                Sync();
            }
        };
        mute = B(T("Sessiz", "Mute"), 480, 245, 170,
                 () =>
                 {
                     if (Choice != null)
                     {
                         Choice.Muted = !Choice.Muted;
                         Sync();
                     }
                 });
        test = B(T("Mikrofon testi • 10 sn", "Test mic • 10 s"), 657, 245, 253, ToggleTest);
        meter = P(480, 301, 430, 132,
                  g =>
                  {
                      UI.Fill(g, UI.Panel, 0, 0, 429, 131);
                      UI.Text(g, T("Seçili kanal", "Selected channel"), 14, 8, 380, 28, UI.Ink);
                      UI.Bar(g, 14, 40, 398, 10, peak, UI.Accent);
                      UI.Text(g, capture == null ? T("Mikrofon kapalı", "Mic test off") : mic.FriendlyName,
                              14, 66, 396, 26, UI.Ink);
                      UI.Bar(g, 14, 97, 398, 10, micPeak, UI.Hex("79DBD1"));
                  });
        L(T("Yeni açılan uygulamalar için Yenile'ye bas.", "Refresh to find recently opened apps."), 480, 440,
          428, 43, 13);
        presets = Add(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = UI.Face(16) }, 26,
                      511, 235, 32);
        presets.Items.AddRange(new[] { T("Oyun", "Gaming"), T("Odak", "Focus"), T("Toplantı", "Meeting") });
        presets.SelectedIndex = 0;
        B(T("Profili kaydet", "Save profile"), 273, 503, 182, () => Profile(false));
        B(T("Uygula", "Apply"), 467, 503, 130, () => Profile(true));
        Shown += (s, e) =>
        {
            LoadDevice();
            Every(this, 100, Sample);
        };
        FormClosed += (s, e) => ClearAudio();
    }
    void ClearAudio()
    {
        StopTest();
        list.Items.Clear();
        foreach (var c in channels)
            if (c.Session != null)
                c.Session.Dispose();
        channels.Clear();
        if (speaker != null)
            speaker.Dispose();
        if (enumerator != null)
            enumerator.Dispose();
        speaker = null;
        enumerator = null;
    }
    void LoadDevice()
    {
        ClearAudio();
        Sync();
        try
        {
            enumerator = new MMDeviceEnumerator();
            speaker = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            endpoint.Text = speaker.FriendlyName;
            channels.Add(
                new Channel { Device = speaker, Name = T("Ana ses", "Master volume"), Key = "@master" });
            var sessions = speaker.AudioSessionManager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                AudioSessionControl session = null;
                try
                {
                    session = sessions[i];
                    var id = (int)session.GetProcessID;
                    string name = "System";
                    if (id != 0)
                        using (var p = Process.GetProcessById(id)) name = p.ProcessName;
                    if (session.SimpleAudioVolume == null)
                    {
                        session.Dispose();
                        continue;
                    }
                    channels.Add(new Channel { Session = session, Name = name, Key = name });
                }
                catch
                {
                    if (session != null)
                        session.Dispose();
                }
            }
            list.Set(channels.Select(
                c => new Row(c.Name, c.Session == null ? endpoint.Text : T("Uygulama", "Application"), "",
                             c)));
            Status.Text =
                T("Çıkışı Windows ayarlarından değiştirip Yenile'ye bas. Test sırasında kayıt saklanmaz.",
                  "Change output in Sound settings and refresh. No mic recordings are saved.");
        }
        catch (Exception e)
        {
            endpoint.Text = T("Çıkışa erişilemiyor", "Output unavailable");
            Status.Text = e.Message;
        }
    }
    void Sync()
    {
        var c = Choice;
        level.Enabled = mute.Enabled = c != null;
        if (c == null)
        {
            label.Text = "";
            return;
        }
        try
        {
            level.Value = Math.Max(0, Math.Min(100, (int)Math.Round(c.Level * 100)));
            label.Text = c.Name + "    /    " + level.Value + "%";
            mute.Text = c.Muted ? T("Sesi aç", "Unmute") : T("Sessiz", "Mute");
            list.Current.Value = c.Muted ? T("Sessiz", "Muted") : level.Value + "%";
            list.Invalidate();
        }
        catch
        {
            Status.Text = T("Oturum sona erdi. Yenile'ye bas.", "Session ended. Refresh the list.");
        }
    }
    void ToggleTest()
    {
        if (capture != null)
        {
            StopTest();
            return;
        }
        try
        {
            if (enumerator == null)
                return;
            mic = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Multimedia);
            capture = new WasapiCapture(mic);
            ticks = 100;
            capture.RecordingStopped += (s, e) =>
            {
                if (e.Exception != null)
                    Put(this, () =>
                              {
                                  if (s == capture)
                                  {
                                      StopTest();
                                      Warn(e.Exception.Message);
                                  }
                              });
            };
            capture.StartRecording();
            test.Text = T("Testi bitir", "End test");
        }
        catch (Exception ex)
        {
            StopTest();
            Warn(ex.Message);
        }
    }
    void StopTest()
    {
        var old = capture;
        capture = null;
        if (old != null)
        {
            try
            {
                old.StopRecording();
            }
            finally
            {
                old.Dispose();
            }
        }
        if (mic != null)
            mic.Dispose();
        mic = null;
        micPeak = 0;
        test.Text = T("Mikrofon testi • 10 sn", "Test mic • 10 s");
    }
    int counter;
    void Sample()
    {
        try
        {
            peak = Choice == null ? 0 : Choice.Peak;
        }
        catch
        {
            peak = 0;
        }
        if (capture != null)
        {
            try
            {
                micPeak = mic.AudioMeterInformation.MasterPeakValue;
            }
            catch
            {
                micPeak = 0;
            }
            if (--ticks <= 0)
                StopTest();
        }
        if (++counter % 10 == 0 && !level.Capture)
        {
            foreach (Row r in list.Items)
                try
                {
                    var c = (Channel)r.Data;
                    r.Value = c.Muted ? T("Sessiz", "Muted") : Math.Round(c.Level * 100) + "%";
                }
                catch
                {
                    r.Value = "—";
                }
            Sync();
        }
        meter.Invalidate();
    }
    void Profile(bool apply)
    {
        if (channels.Count == 0)
            return;
        string key = "mix" + presets.SelectedIndex;
        if (!apply)
        {
            var lines = new List<string>();
            foreach (var c in channels.GroupBy(v => v.Key).Select(group => group.First()))
                try
                {
                    lines.Add(c.Key + "\t" + Math.Round(c.Level * 100) + "\t" + (c.Muted ? "1" : "0"));
                }
                catch
                {
                }
            Save(key, String.Join("\n", lines));
            Status.Text = T("Profil kaydedildi.", "Profile saved.");
            return;
        }
        string data = Read(key);
        if (data == "")
        {
            Warn(T("Önce profili kaydet.", "Save a profile first."));
            return;
        }
        if (!Ask(T("Ana ses dahil kaydedilmiş seviyeler uygulanacak. Devam?",
                   "Apply saved levels, including master volume?")))
            return;
        int n = 0;
        foreach (var line in data.Split('\n'))
        {
            var f = line.Split('\t');
            int vol;
            bool muted;
            if (!Channel.Decode(line, out vol, out muted))
                continue;
            foreach (var c in channels.Where(v => v.Key == f[0]))
                try
                {
                    c.Level = vol / 100f;
                    c.Muted = muted;
                    n++;
                }
                catch
                {
                }
        }
        Sync();
        Status.Text = n + T(" kanal güncellendi.", " channels updated.");
    }
}
}
