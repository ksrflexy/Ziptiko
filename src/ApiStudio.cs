using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;
using System.Xml;
using static Flexy.Core;

namespace Flexy
{
class Reply
{
    public string Label, Headers, Text;
    public int Code, Bytes;
    public long Ms;
}
static class Api
{
    const int Limit = 1024 * 1024;
    public static Uri Address(string input)
    {
        Uri uri;
        if (!Uri.TryCreate(input.Trim(), UriKind.Absolute, out uri) || uri.UserInfo != "" ||
            uri.Fragment != "" || !(uri.Scheme == "https" || uri.Scheme == "http" && uri.IsLoopback))
            throw new FormatException(T("HTTPS veya yerel HTTP adresi gir. URL içine parola ekleme.",
                                        "Use HTTPS or loopback HTTP. No embedded credentials or fragments."));
        return uri;
    }
    public static string Pretty(string json)
    {
        if (String.IsNullOrWhiteSpace(json))
            return "";
        byte[] data = Encoding.UTF8.GetBytes(json);
        if (data.Length > Limit)
            throw new InvalidDataException("1 MiB");
        var quotas = new XmlDictionaryReaderQuotas { MaxDepth = 64, MaxArrayLength = Limit,
                                                     MaxStringContentLength = Limit, MaxBytesPerRead = 16384,
                                                     MaxNameTableCharCount = 65536 };
        using (var reader =
                   JsonReaderWriterFactory.CreateJsonReader(data, quotas)) using (var ms = new MemoryStream())
        {
            using (var writer =
                       JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.UTF8, false, true, "  "))
            {
                reader.MoveToContent();
                writer.WriteNode(reader, true);
                writer.Flush();
            }
            if (ms.Length > 4 * Limit)
                throw new InvalidDataException();
            return Encoding.UTF8.GetString(ms.ToArray()).TrimStart('\uFEFF');
        }
    }
    public static HttpRequestMessage Build(string method, string url, string headers, string body,
                                           string token)
    {
        var uri = Address(url);
        if (!new[] { "GET", "POST", "PUT", "PATCH", "DELETE", "HEAD" }.Contains(method))
            throw new FormatException();
        var req = new HttpRequestMessage(new HttpMethod(method), uri);
        try
        {
            req.Headers.Accept.ParseAdd("application/json");
            if (token.Length > 0)
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
            foreach (var line in headers.Replace("\r\n", "\n").Split('\n'))
            {
                if (String.IsNullOrWhiteSpace(line))
                    continue;
                int i = line.IndexOf(':');
                if (i <= 0 || line.Any(Char.IsControl))
                    throw new FormatException(
                        T("Her satır için Ad: Değer kullan.", "Use Name: Value on each line."));
                string name = line.Substring(0, i).Trim(), value = line.Substring(i + 1).Trim();
                if (new[] { "host", "content-length", "transfer-encoding", "connection",
                            "proxy-authorization", "authorization", "cookie", "upgrade", "te", "trailer",
                            "expect", "content-type" }
                        .Contains(name.ToLowerInvariant()))
                    throw new FormatException(T("Yönetilen başlık: ", "Reserved header: ") + name);
                if (name.Equals("Accept", StringComparison.OrdinalIgnoreCase))
                    req.Headers.Accept.Clear();
                req.Headers.Add(name, value);
            }
            if (method != "GET" && method != "HEAD" && body.Length > 0)
            {
                if (Encoding.UTF8.GetByteCount(body) > Limit)
                    throw new InvalidDataException("1 MiB");
                req.Content = new StringContent(body, Encoding.UTF8, "application/json");
            }
            return req;
        }
        catch
        {
            req.Dispose();
            throw;
        }
    }
    public static async Task<byte[]> ReadBody(Stream input, CancellationToken ct)
    {
        var chunk = new byte[8192];
        using (var buffer = new MemoryStream())
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                int n = await input.ReadAsync(chunk, 0, chunk.Length, ct).ConfigureAwait(false);
                if (n == 0)
                    break;
                if (buffer.Length + n > Limit)
                    throw new InvalidDataException(
                        T("Yanıt 1 MiB sınırını aştı.", "Response exceeds the 1 MiB limit."));
                buffer.Write(chunk, 0, n);
            }
            return buffer.ToArray();
        }
    }
    public static async Task<Reply> Request(HttpClient client, HttpRequestMessage request,
                                            CancellationToken ct)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        using (var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct)
                                  .ConfigureAwait(false))
        {
            using (ct.Register(response.Dispose)) using (
                var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
            {
                byte[] bytes = await ReadBody(stream, ct).ConfigureAwait(false);
                clock.Stop();
                string text = Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');
                if (text.TrimStart().StartsWith("{") || text.TrimStart().StartsWith("["))
                {
                    try
                    {
                        text = Pretty(text);
                    }
                    catch
                    {
                    }
                }
                return new Reply { Text = text,
                                   Code = (int)response.StatusCode,
                                   Label = (int)response.StatusCode + " " + response.ReasonPhrase,
                                   Headers =
                                       response.Headers.ToString() + response.Content.Headers.ToString(),
                                   Ms = clock.ElapsedMilliseconds,
                                   Bytes = bytes.Length };
            }
        }
    }
}
class Tool : Frame
{
    public const string Id = "ApiStudio", Tint = "FFC378";
    readonly HttpClient client = new HttpClient(
        new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, UseDefaultCredentials = false,
                                AutomaticDecompression =
                                    DecompressionMethods.Deflate | DecompressionMethods.GZip });
    ComboBox method, history;
    TextBox url, body, headers, token, output;
    Chip submit, bodyTab, headerTab, prettyTab, replyTab, replyHeaders, copy;
    Pad info;
    Reply reply;
    CancellationTokenSource active;
    bool showHeaders;
    public Tool()
        : base(T("API Studio    /    HTTP istekleri ve JSON yanıtları",
                 "API Studio    /    HTTP requests and JSON responses"))
    {
        Text = "Flexy API Studio";
        Controls.OfType<Label>().First(l => l.Text == "Flexy ApiStudio").Text = Text;
        method = Combo(26, 111, 124);
        method.Items.AddRange(new[] { "GET", "POST", "PUT", "PATCH", "DELETE", "HEAD" });
        method.SelectedIndex = 0;
        url = Input(160, 111, 606);
        url.Text = "https://example.com/";
        submit = B(T("Gönder", "Send"), 776, 105, 134, Run, true);
        bodyTab = B(T("Gövde", "Body"), 26, 163, 99, () => Editor(false));
        headerTab = B(T("Başlıklar", "Headers"), 133, 163, 115, () => Editor(true));
        prettyTab = B(T("JSON düzenle", "Format JSON"), 256, 163, 194, Format);
        replyTab = B(T("Yanıt", "Response"), 469, 163, 116, () => ShowOutput(false));
        replyHeaders = B(T("Başlıklar", "Headers"), 593, 163, 124, () => ShowOutput(true));
        copy = B(T("Kopyala", "Copy"), 725, 163, 185,
                 () =>
                 {
                     if (output.TextLength > 0)
                         Clipboard.SetText(output.Text);
                 });
        body = EditorBox(26, 214, 424, 242);
        headers = EditorBox(26, 214, 424, 242);
        output = EditorBox(469, 214, 441, 242);
        output.ReadOnly = true;
        L("Bearer", 26, 469, 75, 30, 14, true);
        token = Input(101, 469, 349);
        token.UseSystemPasswordChar = true;
        token.MaxLength = 8192;
        info = P(469, 467, 441, 36,
                 g =>
                 {
                     UI.Fill(g, UI.Active, 0, 0, 440, 35, 8);
                     UI.Text(g, reply == null ? T("Yanıt bekleniyor", "Awaiting response") : reply.Label, 10,
                             2, 223, 31, UI.Ink, 14, true);
                     if (reply != null)
                         UI.Text(g, reply.Ms + " ms    •    " + Core.Size(reply.Bytes), 236, 2, 192, 31,
                                 UI.Ink, 13, true, true);
                 });
        L(T("Son istekler", "Recent requests"), 26, 510, 140, 36, 14, true);
        history = Combo(169, 513, 587);
        history.TabStop = true;
        B(T("Temizle", "Clear"), 768, 506, 142,
          () =>
          {
              if (active == null)
              {
                  history.Items.Clear();
                  body.Clear();
                  headers.Clear();
                  token.Clear();
                  url.Clear();
                  ResetReply();
                  Editor(false);
              }
          });
        method.SelectedIndexChanged += (s, e) => Editor(headers.Visible);
        Editor(false);
        ShowOutput(false);
        FormClosing += (s, e) =>
        {
            if (active != null)
            {
                e.Cancel = true;
                active.Cancel();
            }
        };
        FormClosed += (s, e) => client.Dispose();
        url.TextChanged += (s, e) =>
        {
            if (active == null)
                token.Clear();
        };
    }
    ComboBox Combo(int x, int y, int width)
    {
        return Add(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = UI.Panel,
                                  ForeColor = UI.Ink, Font = UI.Face(16) },
                   x, y, width, 34);
    }
    TextBox EditorBox(int x, int y, int w, int h)
    {
        return Add(new TextBox { Multiline = true, AcceptsReturn = true, AcceptsTab = true,
                                 ScrollBars = ScrollBars.Both, WordWrap = false,
                                 Font = new Font("Consolas", 14, FontStyle.Regular, GraphicsUnit.Pixel),
                                 BackColor = UI.Panel, ForeColor = UI.Ink,
                                 BorderStyle = BorderStyle.FixedSingle, MaxLength = 1048576 },
                   x, y, w, h);
    }
    void Editor(bool custom)
    {
        bool enabled = method.Text != "GET" && method.Text != "HEAD";
        headers.Visible = custom;
        body.Visible = !custom;
        body.ReadOnly = !enabled;
        bodyTab.Primary = !custom;
        headerTab.Primary = custom;
        bodyTab.Invalidate();
        headerTab.Invalidate();
        prettyTab.Enabled = !custom && enabled && active == null;
        if (active == null)
            Status.Text = custom    ? T("Her satıra bir başlık gir. Örnek: X-Client: Flexy",
                                        "One header per line. Example: X-Client: Flexy")
                          : enabled ? T("JSON metni gir. Göndermek için Ctrl + Enter.",
                                        "Enter JSON. Ctrl + Enter to send.")
                                    : T("GET ve HEAD gövde kullanmaz. Ctrl + Enter ile gönder.",
                                        "GET and HEAD have no request body. Ctrl + Enter to send.");
    }
    void Format()
    {
        try
        {
            body.Text = Api.Pretty(body.Text);
        }
        catch
        {
            Warn(T("JSON biçimini kontrol et.", "Check the JSON format."));
        }
    }
    void ResetReply()
    {
        reply = null;
        ShowOutput(false);
        info.Invalidate();
    }
    void ShowOutput(bool h)
    {
        showHeaders = h;
        replyTab.Primary = !h;
        replyHeaders.Primary = h;
        replyTab.Invalidate();
        replyHeaders.Invalidate();
        output.Text = reply == null ? "" : h ? reply.Headers : reply.Text;
        copy.Enabled = output.TextLength > 0;
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys k)
    {
        if (k == (Keys.Control | Keys.Enter))
        {
            if (active == null)
                Run();
            return true;
        }
        return base.ProcessCmdKey(ref msg, k);
    }
    void Busy(bool busy)
    {
        LockSettings(busy);
        url.ReadOnly = token.ReadOnly = headers.ReadOnly = busy;
        method.Enabled = bodyTab.Enabled = headerTab.Enabled = !busy;
        if (busy)
        {
            body.ReadOnly = true;
            prettyTab.Enabled = false;
        }
        else
            Editor(headers.Visible);
        submit.Text = busy ? T("İptal", "Cancel") : T("Gönder", "Send");
    }
    async void Run()
    {
        if (active != null)
        {
            active.Cancel();
            return;
        }
        try
        {
            using (var req = Api.Build(method.Text, url.Text, headers.Text, body.Text, token.Text))
            {
                if (!new[] { "GET", "HEAD" }.Contains(method.Text) &&
                    !Ask(method.Text + "   " + req.RequestUri.GetLeftPart(UriPartial.Authority) + "\n" +
                         T("Bu istek sunucudaki verileri değiştirebilir. Gönderilsin mi?",
                           "This request may change data. Send it?")))
                    return;
                active = new CancellationTokenSource(TimeSpan.FromSeconds(25));
                Busy(true);
                ResetReply();
                Status.Text = T("İstek gönderiliyor…", "Sending request…");
                reply = await Api.Request(client, req, active.Token);
                if (IsDisposed)
                    return;
                ShowOutput(showHeaders);
                info.Invalidate();
                history.Items.Insert(0, DateTime.Now.ToString("HH:mm:ss") + "   " + method.Text + "   " +
                                            req.RequestUri.GetLeftPart(UriPartial.Authority) + "   /   " +
                                            reply.Code + "   /   " + reply.Ms + " ms");
                if (history.Items.Count > 25)
                    history.Items.RemoveAt(25);
                history.SelectedIndex = 0;
            }
        }
        catch (Exception e)
        {
            output.Text = active != null && active.IsCancellationRequested
                              ? T("İptal edildi veya süre doldu.", "Cancelled or timed out.")
                              : e.GetBaseException().Message;
        }
        finally
        {
            if (active != null)
            {
                active.Dispose();
                active = null;
                Busy(false);
            }
        }
    }
}
}
