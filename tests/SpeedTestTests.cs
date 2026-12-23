using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace WinSpeed.Tests
{
    /// <summary>Runs the speed test against a small local server.</summary>
    public class SpeedTestTests
    {
        sealed class Server : IDisposable
        {
            readonly HttpListener listener = new HttpListener();
            public readonly string Url;

            public Server(Action<HttpListenerContext> handle)
            {
                var probe = new TcpListener(IPAddress.Loopback, 0);
                probe.Start();
                Url = "http://localhost:" + ((IPEndPoint)probe.LocalEndpoint).Port;
                probe.Stop();
                listener.Prefixes.Add(Url + "/");
                listener.Start();
                Task.Run(async () =>
                {
                    while (true)
                    {
                        HttpListenerContext c;
                        try { c = await listener.GetContextAsync(); } catch { return; }
                        _ = Task.Factory.StartNew(() => { try { handle(c); } catch { } }, TaskCreationOptions.LongRunning);
                    }
                });
            }

            public void Dispose() => listener.Close();
        }

        static bool IsLatency(HttpListenerContext c) => c.Request.Url.Query == "?bytes=0" || c.Request.Url.AbsolutePath.Contains("trace");

        static void Reply(HttpListenerContext c, int status, int bytes = 0)
        {
            c.Request.InputStream.CopyTo(System.IO.Stream.Null);
            c.Response.StatusCode = status;
            c.Response.ContentLength64 = bytes;
            if (bytes > 0) c.Response.OutputStream.Write(new byte[bytes], 0, bytes);
            c.Response.Close();
        }

        [Fact]
        public async Task MeasuresBothDirections()
        {
            using (var srv = new Server(c => Reply(c, 200, IsLatency(c) || c.Request.HttpMethod == "POST" ? 0 : 1_000_000)))
            {
                var r = await new SpeedTest(srv.Url, 1).RunAsync(CancellationToken.None);
                Assert.True(r.DownBps > 0);
                Assert.True(r.UpBps > 0);
                Assert.True(r.PingMs > 0);
            }
        }

        [Theory]
        [InlineData("GET")]
        [InlineData("POST")]
        public async Task RefusedRequestsAreAnErrorNotAResult(string refused)
        {
            using (var srv = new Server(c => Reply(c, !IsLatency(c) && c.Request.HttpMethod == refused ? 429 : 200, IsLatency(c) ? 0 : 5000)))
                await Assert.ThrowsAsync<HttpRequestException>(() => new SpeedTest(srv.Url, 1).RunAsync(CancellationToken.None));
        }

        [Fact]
        public async Task DeadConnectionDoesNotHangTheTest()
        {
            using (var stop = new ManualResetEventSlim())
            using (var srv = new Server(c =>
            {
                if (IsLatency(c) || c.Request.HttpMethod == "POST") { Reply(c, 200); return; }
                c.Response.ContentLength64 = 10_000_000;
                c.Response.OutputStream.Write(new byte[200_000], 0, 200_000); // then silence
                c.Response.OutputStream.Flush();
                stop.Wait(30000);
            }))
            {
                var run = new SpeedTest(srv.Url, 1).RunAsync(CancellationToken.None);
                var first = await Task.WhenAny(run, Task.Delay(15000));
                stop.Set();
                Assert.Same(run, first);
                Assert.True((await run).PingMs > 0);
            }
        }
    }
}
