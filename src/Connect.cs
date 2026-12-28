using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static Flexy.Core;

namespace Flexy
{
static class Transfer
{
    public const long MaxBytes = 32L * 1024 * 1024 * 1024;
    const int Magic = 0x46584331;
    static UTF8Encoding utf8 = new UTF8Encoding(false, true);
    public static bool Lan(IPAddress address)
    {
        var b = address.GetAddressBytes();
        return b.Length == 4 &&
               (b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168));
    }
    public static bool SafeName(string name)
    {
        if (String.IsNullOrWhiteSpace(name) || name.Length > 180 || name.Trim() != name ||
            name.EndsWith(".") || name.IndexOfAny("<>:\"/\\|?*".ToCharArray()) >= 0 ||
            name.Any(c => Char.IsControl(c) ||
                          Char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format))
            return false;
        string stem = name.Split('.') [0].Trim().ToUpperInvariant();
        if (new[] { "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$" }.Contains(stem))
            return false;
        return !(stem.Length == 4 && (stem.StartsWith("COM") || stem.StartsWith("LPT")) &&
                 "0123456789¹²³".Contains(stem[3]));
    }
    public static string Suggested(string name)
    {
        string[] known = { ".png", ".jpg", ".jpeg", ".webp", ".bmp",  ".mp3",  ".wav",  ".mp4",
                           ".mkv", ".pdf", ".txt",  ".zip",  ".json", ".docx", ".xlsx", ".pptx" };
        return known.Contains(Path.GetExtension(name).ToLowerInvariant()) ? name : name + ".received";
    }
    public static IPEndPoint Parse(string text, out string pin)
    {
        var fields = text.Trim().Split(':', '/');
        IPAddress ip;
        int port;
        if (fields.Length != 3 || !IPAddress.TryParse(fields[0], out ip) || !Lan(ip) ||
            ip.ToString() != fields[0] || !int.TryParse(fields[1], out port) || port < 1024 || port > 65535 ||
            fields[2].Length != 64 || !fields[2].All(Uri.IsHexDigit))
            throw new FormatException(T("Alıcının ürettiği davetin tamamını yapıştır.",
                                        "Paste the complete invitation from the receiver."));
        pin = fields[2].ToUpperInvariant();
        return new IPEndPoint(ip, port);
    }
    public static X509Certificate2 Certificate()
    {
        // Re-import with a temporary key container so Schannel can load the key on .NET Framework.
        using (var rsa = new RSACng(2048))
        {
            var req = new CertificateRequest("CN=FlexyConnect", rsa, HashAlgorithmName.SHA256,
                                             RSASignaturePadding.Pkcs1);
            using (var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),
                                                   DateTimeOffset.UtcNow.AddHours(2)))
            {
                string password = Guid.NewGuid().ToString("N");
                return new X509Certificate2(cert.Export(X509ContentType.Pfx, password), password,
                                            X509KeyStorageFlags.UserKeySet);
            }
        }
    }
    public static string Pin(X509Certificate cert)
    {
        using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(cert.GetRawCertData()))
            .Replace("-", "");
    }
    public static SslStream Server(TcpClient client, X509Certificate2 cert)
    {
        var stream = new SslStream(client.GetStream(), false);
        try
        {
            stream.AuthenticateAsServer(cert, false, SslProtocols.Tls12, false);
            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
    public static SslStream Client(TcpClient client, string expected)
    {
        // Trust is anchored to the entire SHA-256 fingerprint received out of band.
        var stream = new SslStream(client.GetStream(), false,
                                   (s, c, chain, errors) => c != null && Pin(c) == expected);
        try
        {
            stream.AuthenticateAsClient("FlexyConnect", null, SslProtocols.Tls12, false);
            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
    public static byte[] Pump(Stream from, Stream to, long length, Action<long, long> progress,
                              CancellationToken ct)
    {
        if (length < 0 || length > MaxBytes)
            throw new InvalidDataException();
        var buffer = new byte[65536];
        long received = 0;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        using (var hash = SHA256.Create())
        {
            while (received < length)
            {
                ct.ThrowIfCancellationRequested();
                int read = from.Read(buffer, 0, (int)Math.Min(buffer.Length, length - received));
                if (read < 1)
                    throw new EndOfStreamException();
                hash.TransformBlock(buffer, 0, read, buffer, 0);
                to.Write(buffer, 0, read);
                received += read;
                if (clock.ElapsedMilliseconds >= 130 || received == length)
                {
                    progress(received, length);
                    clock.Restart();
                }
            }
            hash.TransformFinalBlock(buffer, 0, 0);
            return hash.Hash;
        }
    }
    public static void Send(Stream stream, string path, Action<long, long> progress, CancellationToken ct)
    {
        var name = Path.GetFileName(path);
        if (!SafeName(name))
            throw new InvalidDataException(T("Dosya adı uygun değil.", "Unsupported file name."));
        using (var source = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read)) using (
            var w = new BinaryWriter(stream, utf8, true))
        {
            if (source.Length > MaxBytes)
                throw new InvalidDataException("32 GB");
            byte[] raw = utf8.GetBytes(name);
            w.Write(Magic);
            w.Write(raw.Length);
            w.Write(raw);
            w.Write(source.Length);
            w.Flush();
            if (stream.ReadByte() != 1)
                throw new IOException(
                    T("Alıcı reddetti veya bağlantı kesildi.", "Declined or disconnected."));
            var digest = Pump(source, stream, source.Length, progress, ct);
            w.Write(digest);
            w.Flush();
            if (stream.ReadByte() != 2)
                throw new IOException(T("Kayıt doğrulanamadı.", "Save was not confirmed."));
        }
    }
    public static string Receive(Stream stream, Func<string, long, string> decide,
                                 Action<long, long> progress, CancellationToken ct)
    {
        using (var r = new BinaryReader(stream, utf8, true))
        {
            if (r.ReadInt32() != Magic)
                throw new InvalidDataException();
            int n = r.ReadInt32();
            if (n < 1 || n > 720)
                throw new InvalidDataException();
            string name = utf8.GetString(r.ReadBytes(n));
            long length = r.ReadInt64();
            if (!SafeName(name) || length < 0 || length > MaxBytes)
                throw new InvalidDataException();
            var dest = decide(name, length);
            ct.ThrowIfCancellationRequested();
            if (dest == null)
            {
                stream.WriteByte(0);
                stream.Flush();
                throw new OperationCanceledException();
            }
            if (File.Exists(dest))
                throw new IOException(T("Bu dosya zaten var.", "Destination already exists."));
            var tmp = Path.Combine(Path.GetDirectoryName(dest),
                                   ".flexy-" + Guid.NewGuid().ToString("N") + ".partial");
            bool created = false;
            try
            {
                using (var file = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    stream.WriteByte(1);
                    stream.Flush();
                    byte[] digest = Pump(stream, file, length, progress, ct);
                    if (!digest.SequenceEqual(r.ReadBytes(32)))
                        throw new InvalidDataException(T("Dosya özeti eşleşmedi.", "Checksum mismatch."));
                    file.Flush(true);
                }
                ct.ThrowIfCancellationRequested();
                File.Move(tmp, dest);
                created = false;
                try
                {
                    stream.WriteByte(2);
                    stream.Flush();
                }
                catch (IOException)
                {
                }
                return dest;
            }
            finally
            {
                if (created)
                    File.Delete(tmp);
            }
        }
    }
}
class Tool : Frame
{
    public const string Id = "Connect", Tint = "67E5C8";
    TextBox invitation, target;
    ComboBox adapter;
    Chip receive, send, pick, cancel, copy;
    Pad graph;
    string file, detail, caption;
    double fraction;
    CancellationTokenSource job;
    public Tool()
        : base(T("Yerel ağ üzerinden tek dosya aktarımı    /    TLS 1.2",
                 "Single-file transfer over your LAN    /    TLS 1.2"))
    {
        L(T("01    Bu bilgisayara al", "01    Receive here"), 26, 105, 412, 36, 20, true);
        L(T("02    Diğer bilgisayara gönder", "02    Send to another computer"), 485, 105, 422, 36, 20, true);
        adapter = Add(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = UI.Face(16) }, 26,
                      157, 223, 34);
        receive = B(T("Davet oluştur", "Create invitation"), 258, 151, 190, () => Run(true), true);
        invitation = Field(26);
        invitation.ReadOnly = true;
        copy =
            B(T("Daveti kopyala", "Copy invitation"), 26, 283, 158, () => Clipboard.SetText(invitation.Text));
        copy.Enabled = false;
        L(T("Süre 3 dakika • Tek bağlantı", "3 minutes • Single connection"), 194, 282, 260, 38, 13);
        pick = B(T("Dosya seç", "Choose file"), 485, 151, 157, Choose);
        L(T("Bir dosya • En fazla 32 GB", "One file • 32 GB limit"), 656, 152, 250, 36);
        target = Field(485);
        target.TextChanged += (s, e) => Ready();
        send = B(T("Gönder", "Send"), 485, 283, 157, () => Run(false), true);
        L(T("Davet kodunu yukarıya yapıştır.", "Paste invitation above."), 654, 281, 250, 40, 13);
        caption = T("Aktarıma hazır", "Ready to transfer");
        detail = T("Aynı özel ağa bağlı iki bilgisayarda Connect'i aç.",
                   "Open Connect on two computers on the same private network.");
        graph = P(26, 346, 881, 132,
                  g =>
                  {
                      UI.Fill(g, UI.Panel, 0, 0, 880, 131);
                      UI.Text(g, caption, 19, 11, 700, 34, UI.Ink, 20, true);
                      UI.Text(g, Math.Floor(fraction * 100) + "%", 722, 11, 137, 34,
                              Core.Light ? UI.Ink : UI.Accent, 21, true, true);
                      UI.Text(g, detail, 20, 47, 837, 32, UI.Dim);
                      UI.Bar(g, 20, 94, 840, 11, fraction, UI.Accent);
                  });
        cancel = B(T("İptal", "Cancel"), 745, 502, 163,
                   () =>
                   {
                       if (job != null)
                           job.Cancel();
                   });
        L(T("Alıcı her aktarımı onaylar. Mevcut dosyaların üzerine yazılmaz.",
            "The receiver approves each transfer. Existing files are never overwritten."),
          26, 499, 704, 45);
        Status.Text = T("Daveti yalnızca dosyayı gönderecek kişiyle paylaş.",
                        "Share the invitation only with the intended sender.");
        Shown += (s, e) =>
        {
            try
            {
                foreach (var ip in NetworkInterface.GetAllNetworkInterfaces()
                             .Where(i => i.OperationalStatus == OperationalStatus.Up)
                             .SelectMany(i => i.GetIPProperties().UnicastAddresses)
                             .Select(a => a.Address)
                             .Where(Transfer.Lan)
                             .Distinct())
                    adapter.Items.Add(ip);
                if (adapter.Items.Count > 0)
                    adapter.SelectedIndex = 0;
                else
                    Status.Text = T("Özel IPv4 adresi bulunamadı. Ağ bağlantını kontrol et.",
                                    "No private IPv4 address found. Check your network.");
            }
            catch (Exception ex)
            {
                Status.Text = ex.Message;
            }
            Ready();
        };
        FormClosing += (s, e) =>
        {
            if (job != null)
            {
                e.Cancel = true;
                job.Cancel();
            }
        };
        Ready();
    }
    TextBox Field(int x)
    {
        return Add(new TextBox { Font = UI.Face(14), Multiline = true, BackColor = UI.Panel,
                                 ForeColor = UI.Ink, MaxLength = 128 },
                   x, 202, 422, 66);
    }
    void Ready()
    {
        bool free = job == null;
        LockSettings(!free);
        pick.Enabled = adapter.Enabled = target.Enabled = free;
        cancel.Enabled = !free;
        receive.Enabled = free && adapter.SelectedIndex >= 0;
        send.Enabled = free && file != null && target.TextLength > 0;
    }
    void Choose()
    {
        using (var d = new OpenFileDialog()) if (d.ShowDialog() == DialogResult.OK)
        {
            file = d.FileName;
            detail = Path.GetFileName(file) + "    /    " + Core.Size(new FileInfo(file).Length);
            caption = T("Gönderilecek dosya", "Selected file");
            fraction = 0;
            graph.Invalidate();
            Ready();
        }
    }
    string Confirm(string peer, string name, long bytes)
    {
        if (!Ask(peer + "\n" + name + "  •  " + Core.Size(bytes) + "\n\n" +
                 T("Bu bilgisayardan dosya bekliyor musun?",
                   "Are you expecting this file from this computer?")))
            return null;
        using (var d = new SaveFileDialog { FileName = Transfer.Suggested(name), AddExtension = false,
                                            Title = T("Yeni bir konum seç",
                                                      "Choose a new file name") }) return d.ShowDialog() ==
                DialogResult.OK
            ? d.FileName
            : null;
    }
    void Progress(long pos, long total)
    {
        Put(this, () =>
                  {
                      fraction = (double)pos / total;
                      caption = T("Aktarılıyor", "Transferring");
                      detail = Core.Size(pos) + " / " + Core.Size(total);
                      graph.Invalidate();
                  });
    }
    async void Run(bool receiving)
    {
        if (job != null)
            return;
        var local = adapter.SelectedItem as IPAddress;
        var code = target.Text;
        job = new CancellationTokenSource();
        var token = job.Token;
        Ready();
        caption = receiving ? T("Davet hazırlanıyor", "Preparing invitation")
                            : T("Alıcı bekleniyor", "Waiting for receiver");
        detail = receiving ? "" : Path.GetFileName(file);
        fraction = 0;
        graph.Invalidate();
        try
        {
            string result = await Task.Run(
                () =>
                {
                    TcpListener listener = null;
                    TcpClient client = null;
                    X509Certificate2 cert = null;
                    try
                    {
                        if (receiving)
                        {
                            cert = Transfer.Certificate();
                            listener = new TcpListener(local, 0);
                            listener.Start(1);
                            string ticket = listener.LocalEndpoint + "/" + Transfer.Pin(cert);
                            Put(this, () =>
                                      {
                                          invitation.Text = ticket;
                                          copy.Enabled = true;
                                          caption = T("Gönderen bekleniyor", "Waiting for sender");
                                          detail = local.ToString();
                                          graph.Invalidate();
                                      });
                            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
                            {
                                timeout.CancelAfter(180000);
                                using (timeout.Token.Register(listener.Stop))
                                {
                                    try
                                    {
                                        client = listener.AcceptTcpClient();
                                    }
                                    catch (SocketException)
                                    {
                                        if (timeout.IsCancellationRequested && !token.IsCancellationRequested)
                                            throw new TimeoutException();
                                        throw;
                                    }
                                }
                            }
                            listener.Stop();
                            var remote = (IPEndPoint)client.Client.RemoteEndPoint;
                            if (!Transfer.Lan(remote.Address))
                                throw new InvalidDataException();
                            Put(this, () =>
                                      {
                                          copy.Enabled = false;
                                          invitation.Clear();
                                      });
                            using (token.Register(client.Close))
                            {
                                client.ReceiveTimeout = client.SendTimeout = 30000;
                                using (var stream = Transfer.Server(client, cert)) return Transfer.Receive(
                                    stream,
                                    (n, b) => (string)Invoke(
                                        (Func<string>)(() => Confirm(remote.Address.ToString(), n, b))),
                                    Progress, token);
                            }
                        }
                        string pin;
                        var address = Transfer.Parse(code, out pin);
                        client = new TcpClient();
                        using (token.Register(client.Close))
                        {
                            if (!client.ConnectAsync(address.Address, address.Port)
                                     .Wait(TimeSpan.FromSeconds(12)))
                                throw new TimeoutException();
                            client.ReceiveTimeout = 180000;
                            client.SendTimeout = 30000;
                            using (var stream = Transfer.Client(client, pin))
                                Transfer.Send(stream, file, Progress, token);
                            return Path.GetFileName(file);
                        }
                    }
                    finally
                    {
                        if (client != null)
                            client.Close();
                        if (listener != null)
                            listener.Stop();
                        if (cert != null)
                            cert.Dispose();
                    }
                });
            fraction = 1;
            caption = T("Aktarım tamamlandı", "Transfer complete");
            detail = result;
        }
        catch (Exception error)
        {
            fraction = 0;
            caption = token.IsCancellationRequested || error is OperationCanceledException
                          ? T("İptal edildi", "Cancelled")
                          : T("Aktarım tamamlanamadı", "Transfer failed");
            detail = token.IsCancellationRequested ? "" : error.GetBaseException().Message;
        }
        finally
        {
            job.Dispose();
            job = null;
            invitation.Clear();
            copy.Enabled = false;
            graph.Invalidate();
            Ready();
        }
    }
}
}
