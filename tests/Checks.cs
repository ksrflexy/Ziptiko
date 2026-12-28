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
#if ApiStudio
    sealed class SampleHandler : System.Net.Http.HttpMessageHandler
    {
        protected override System.Threading.Tasks.Task<System.Net.Http.HttpResponseMessage> SendAsync(
            System.Net.Http.HttpRequestMessage req, CancellationToken ct)
        {
            return System.Threading.Tasks.Task.FromResult(new System.Net.Http.HttpResponseMessage(
                System.Net.HttpStatusCode.Created) { Content = new System.Net.Http.StringContent(
                                                         "{\"ok\":true}") });
        }
    }
#endif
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
#elif Connect
            string code = new string('A', 64), pin;
            Check(Transfer.Parse("192.168.1.17:49152/" + code, out pin).Port == 49152 && pin == code,
                  "invitation parsing");
            Check(!Transfer.Lan(System.Net.IPAddress.Parse("203.0.113.8")) &&
                      Transfer.Lan(System.Net.IPAddress.Parse("172.31.0.10")),
                  "private IPv4 range");
            bool malformed = false;
            try
            {
                Transfer.Parse("10.0.0.1:50324/AB", out pin);
            }
            catch (FormatException)
            {
                malformed = true;
            }
            Check(malformed, "incomplete invitation rejected");
            Check(new[] { "..", "../file", "a:b", "con.txt", "com1", "a\\b", "a\u202Eb", "file.log " }.All(
                      n => !Transfer.SafeName(n)),
                  "invalid file names");
            Check(Transfer.SafeName("örnek.txt") && Transfer.Suggested("demo.exe") == "demo.exe.received",
                  "safe extension suggestion");
            var payload = Enumerable.Range(0, 170003).Select(i => (byte)(i % 251)).ToArray();
            Action<long, long> progress = (n, max) =>
            {};
            using (var input = new MemoryStream(payload)) using (var output = new MemoryStream())
            {
                byte[] digest =
                    Transfer.Pump(input, output, payload.Length, progress, CancellationToken.None);
                using (var h = System.Security.Cryptography.SHA256.Create()) Check(
                    output.ToArray().SequenceEqual(payload) && digest.SequenceEqual(h.ComputeHash(payload)),
                    "multi-frame copy and checksum");
            }
            bool shortRead = false;
            try
            {
                Transfer.Pump(new MemoryStream(payload), Stream.Null, payload.Length + 1, progress,
                              CancellationToken.None);
            }
            catch (EndOfStreamException)
            {
                shortRead = true;
            }
            Check(shortRead, "truncated stream rejected");
            var wire = new MemoryStream();
            using (var w = new BinaryWriter(wire, System.Text.Encoding.UTF8, true))
            {
                w.Write(0x46584331);
                w.Write(5);
                w.Write(System.Text.Encoding.UTF8.GetBytes("f.txt"));
                w.Write((long)payload.Length);
                w.Write((byte)0);
                w.Write(payload);
                w.Write(new byte[32]);
                w.Write((byte)0);
            }
            string dest = Path.Combine(root, "output.txt");
            wire.Position = 0;
            bool corrupt = false;
            try
            {
                Transfer.Receive(wire, (n, l) => dest, progress, CancellationToken.None);
            }
            catch (InvalidDataException)
            {
                corrupt = true;
            }
            Check(corrupt && Directory.GetFiles(root).Length == 0, "checksum mismatch removes partial");
            wire.Position = wire.Length - 33;
            using (var h = System.Security.Cryptography.SHA256.Create())
            {
                var digest = h.ComputeHash(payload);
                wire.Write(digest, 0, digest.Length);
            }
            wire.Position = 0;
            Transfer.Receive(wire, (n, l) => dest, progress, CancellationToken.None);
            Check(File.ReadAllBytes(dest).SequenceEqual(payload), "confirmed data written");
            wire.Position = 0;
            bool clash = false;
            try
            {
                Transfer.Receive(wire, (n, l) => dest, progress, CancellationToken.None);
            }
            catch (IOException)
            {
                clash = true;
            }
            Check(clash, "existing destination preserved");
            wire.Position = 0;
            bool declined = false;
            try
            {
                Transfer.Receive(wire, (n, l) => null, progress, CancellationToken.None);
            }
            catch (OperationCanceledException)
            {
                declined = true;
            }
            Check(declined && Directory.GetFiles(root).Length == 1, "decline without a write");
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                using (var cert = Transfer.Certificate())
                {
                    var server = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
                    server.Start();
                    try
                    {
                        string next = Path.Combine(root, "loopback.txt");
                        var receiving = System.Threading.Tasks.Task.Run(
                            () =>
                            {
                                using (var peer = server.AcceptTcpClient())
                                {
                                    peer.ReceiveTimeout = peer.SendTimeout = 10000;
                                    using (var stream = Transfer.Server(peer, cert)) Transfer.Receive(
                                        stream, (n, l) => next, progress, CancellationToken.None);
                                }
                            });
                        using (var sender = new System.Net.Sockets.TcpClient())
                        {
                            sender.ReceiveTimeout = sender.SendTimeout = 10000;
                            sender.Connect((System.Net.IPEndPoint)server.LocalEndpoint);
                            using (var stream = Transfer.Client(sender, Transfer.Pin(cert)))
                                Transfer.Send(stream, dest, progress, CancellationToken.None);
                        }
                        Check(receiving.Wait(15000) && File.ReadAllBytes(next).SequenceEqual(payload),
                              "Windows TLS loopback");
                    }
                    finally
                    {
                        server.Stop();
                    }
                }
            }
#elif ApiStudio
            Check(Api.Address("http://localhost:5000/api").Port == 5000, "local HTTP");
            Check(Api.Address("https://example.org/path").Scheme == "https", "HTTPS endpoint");
            foreach (string url in new[] { "file:///sample", "http://example.org",
                                           "https://user:pass@example.org", "https://example.org/#token" })
            {
                bool fail = false;
                try
                {
                    Api.Address(url);
                }
                catch (FormatException)
                {
                    fail = true;
                }
                Check(fail, "invalid endpoint rejected");
            }
            using (var req =
                       Api.Build("POST", "https://example.org", "X-App: desktop", "{\"id\":1}", "sample"))
            {
                Check(req.Headers.Authorization.Scheme == "Bearer" &&
                          req.Headers.GetValues("X-App").Single() == "desktop",
                      "request headers");
                Check(req.Content.Headers.ContentType.MediaType == "application/json", "JSON request");
            }
            using (var req = Api.Build("GET", "https://example.org", "", "ignore", ""))
                Check(req.Content == null, "GET omits body");
            bool invalid = false;
            try
            {
                Api.Build("GET", "https://example.org", "Host: unrelated", "", "");
            }
            catch (FormatException)
            {
                invalid = true;
            }
            Check(invalid, "host override blocked");
            var formatted = Api.Pretty("{\"ok\":true,\"items\":[1,2,3]}");
            Check(formatted.Contains("\n") && formatted.Contains("true") && formatted.Contains("items"),
                  "format nested JSON");
            bool capped = false;
            try
            {
                Api.ReadBody(new MemoryStream(new byte[1048577]), CancellationToken.None)
                    .GetAwaiter()
                    .GetResult();
            }
            catch (InvalidDataException)
            {
                capped = true;
            }
            Check(capped, "response bound");
            using (var c = new System.Net.Http.HttpClient(new SampleHandler())) using (
                var req = Api.Build("GET", "https://example.org", "", "", ""))
            {
                var response = Api.Request(c, req, CancellationToken.None).GetAwaiter().GetResult();
                Check(response.Code == 201 && response.Text.Contains("true") && response.Bytes == 11,
                      "HTTP response rendering");
            }
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                var apiListener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
                apiListener.Start();
                try
                {
                    var server = System.Threading.Tasks.Task.Run(
                        () =>
                        {
                            using (var sock = apiListener.AcceptTcpClient()) using (var stream =
                                                                                        sock.GetStream())
                            {
                                sock.ReceiveTimeout = 5000;
                                using (var reader = new StreamReader(stream))
                                {
                                    while (!String.IsNullOrEmpty(reader.ReadLine()))
                                    {
                                    }
                                    var bytes = System.Text.Encoding.ASCII.GetBytes(
                                        "HTTP/1.1 200 OK\r\nContent-Length: 11\r\nContent-Type: " +
                                        "application/json\r\nConnection: close\r\n\r\n{\"ok\":true}");
                                    stream.Write(bytes, 0, bytes.Length);
                                }
                            }
                        });
                    using (var c = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler {
                        UseProxy = false
                    })) using (var req =
                                   Api.Build("GET", "http://" + apiListener.LocalEndpoint + "/", "", "", ""))
                    {
                        var response = Api.Request(c, req, new CancellationTokenSource(10000).Token)
                                           .GetAwaiter()
                                           .GetResult();
                        Check(server.Wait(5000) && response.Code == 200 && response.Text.Contains("true"),
                              "HTTP loopback response");
                    }
                }
                finally
                {
                    apiListener.Stop();
                }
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
