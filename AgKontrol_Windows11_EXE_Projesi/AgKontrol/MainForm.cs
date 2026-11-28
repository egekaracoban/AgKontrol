using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;

namespace AgKontrol;

public sealed class MainForm : Form
{
    private readonly TextBox log = new();
    private readonly Label summary = new();
    private readonly ProgressBar progress = new();
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(45) };
    private readonly SemaphoreSlim scanLimit = new(48);

    public MainForm()
    {
        Text = "Ağ Kontrol";
        Width = 980;
        Height = 720;
        MinimumSize = new Size(820, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(245, 247, 250);
        Font = new Font("Segoe UI", 9.5f);

        var heading = new Label {
            Text = "Ağ Kontrol",
            Font = new Font("Segoe UI", 23, FontStyle.Bold),
            ForeColor = Color.FromArgb(25, 39, 61),
            AutoSize = true,
            Location = new Point(22, 15)
        };
        var sub = new Label {
            Text = "Windows ağ teşhisi • Yerel cihaz taraması • Bağlantı testleri",
            ForeColor = Color.FromArgb(90, 103, 122),
            AutoSize = true,
            Location = new Point(25, 57)
        };
        summary.SetBounds(24, 88, 900, 72);
        summary.BorderStyle = BorderStyle.FixedSingle;
        summary.BackColor = Color.White;
        summary.Padding = new Padding(10);
        summary.Text = "Ağ bilgileri yükleniyor…";

        var panel = new FlowLayoutPanel {
            Location = new Point(22, 174),
            Size = new Size(915, 48),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoScroll = true
        };
        AddButton(panel, "Ağı analiz et", async () => await Analyze());
        AddButton(panel, "Ping / jitter testi", async () => await PingTest());
        AddButton(panel, "İnternet hız testi", async () => await SpeedTest());
        AddButton(panel, "Yerel cihazları tara", async () => await ScanLan());
        AddButton(panel, "DNS önbelleğini temizle", async () => await FlushDns());
        AddButton(panel, "Modem panelini aç", () => OpenRouter());

        progress.SetBounds(24, 230, 910, 8);
        progress.Style = ProgressBarStyle.Continuous;
        progress.Visible = false;

        log.SetBounds(22, 250, 915, 405);
        log.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        log.Multiline = true;
        log.ReadOnly = true;
        log.ScrollBars = ScrollBars.Vertical;
        log.WordWrap = false;
        log.Font = new Font("Consolas", 9.5f);
        log.BackColor = Color.White;
        log.ForeColor = Color.FromArgb(32, 43, 59);

        Controls.AddRange([heading, sub, summary, panel, progress, log]);
        Shown += async (_, _) => await Analyze();
        FormClosed += (_, _) => http.Dispose();
    }

    private void AddButton(FlowLayoutPanel panel, string text, Func<Task> action)
    {
        var b = new Button {
            Text = text,
            AutoSize = true,
            Height = 38,
            Margin = new Padding(0, 0, 8, 5),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(32, 91, 160),
            ForeColor = Color.White,
            Padding = new Padding(10, 2, 10, 2),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.Click += async (_, _) => {
            try { await action(); }
            catch (Exception ex) { Write("HATA: " + ex.Message); }
        };
        panel.Controls.Add(b);
    }

    private void Write(string message)
    {
        if (InvokeRequired) { BeginInvoke(new Action(() => Write(message))); return; }
        log.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }

    private void SetBusy(bool busy, string? message = null)
    {
        progress.Visible = busy;
        progress.Style = busy ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
        if (message != null) summary.Text = message;
        UseWaitCursor = busy;
    }

    private static (NetworkInterface? nic, GatewayIPAddressInformation? gateway, IPAddress? local, int prefix) GetActiveNetwork()
    {
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces()
                     .Where(n => n.OperationalStatus == OperationalStatus.Up))
        {
            var props = nic.GetIPProperties();
            var gw = props.GatewayAddresses.FirstOrDefault(g => g.Address.AddressFamily == AddressFamily.InterNetwork
                                                                  && !g.Address.Equals(IPAddress.Any));
            var uni = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork
                                                                  && !IPAddress.IsLoopback(a.Address));
            if (gw != null && uni != null) return (nic, gw, uni.Address, uni.PrefixLength);
        }
        return (null, null, null, 0);
    }

    private async Task Analyze()
    {
        SetBusy(true, "Ağ analizi yapılıyor…");
        Write("=== AĞ ANALİZİ ===");
        var (nic, gateway, local, prefix) = GetActiveNetwork();
        if (nic == null || gateway == null || local == null)
        {
            Write("Etkin IPv4 ağ bağlantısı veya varsayılan ağ geçidi bulunamadı.");
            summary.Text = "Aktif ağ bağlantısı bulunamadı.";
            SetBusy(false);
            return;
        }

        var props = nic.GetIPProperties();
        var dns = props.DnsAddresses.Select(x => x.ToString()).ToArray();
        var wifi = await RunCommand("netsh", "wlan show interfaces");
        Write($"Bağdaştırıcı: {nic.Name} ({nic.Description})");
        Write($"Bağlantı hızı: {nic.Speed / 1_000_000.0:F0} Mbps (yerel bağlantı hızı; internet hızı değildir)");
        Write($"Yerel IP: {local}/{prefix}");
        Write($"Modem / ağ geçidi: {gateway.Address}");
        Write($"DNS sunucuları: {(dns.Length == 0 ? "Listelenemedi" : string.Join(", ", dns))}");
        Write("--- Wi-Fi bilgisi (Windows netsh) ---");
        Write(string.IsNullOrWhiteSpace(wifi) ? "Wi-Fi ayrıntısı alınamadı." : wifi.Trim());
        summary.Text = $"Bağlı ağ: {nic.Name}   |   IP: {local}   |   Ağ geçidi: {gateway.Address}";
        Write("Not: Buradaki bilgiler ağ yapılandırmasını gösterir; tek başına yavaşlığın sebebini kanıtlamaz.");
        SetBusy(false);
    }

    private async Task PingTest()
    {
        SetBusy(true, "Ping testi: 20 paket gönderiliyor…");
        Write("=== PING / JITTER TESTİ ===");
        var (nic, gw, _, _) = GetActiveNetwork();
        if (gw == null) { Write("Varsayılan ağ geçidi bulunamadı."); SetBusy(false); return; }

        await TestPingTarget("Modem", gw.Address);
        await TestPingTarget("İnternet (1.1.1.1)", IPAddress.Parse("1.1.1.1"));
        SetBusy(false);
    }

    private async Task TestPingTarget(string label, IPAddress address)
    {
        using var ping = new Ping();
        var times = new List<long>();
        int lost = 0;
        for (int i = 0; i < 20; i++)
        {
            try
            {
                var reply = await ping.SendPingAsync(address, 1800);
                if (reply.Status == IPStatus.Success)
                {
                    times.Add(reply.RoundtripTime);
                    Write($"{label}: {reply.RoundtripTime} ms");
                }
                else { lost++; Write($"{label}: yanıt yok ({reply.Status})"); }
            }
            catch (Exception ex) { lost++; Write($"{label}: {ex.Message}"); }
        }
        if (times.Count == 0) { Write($"{label} özeti: yanıt alınamadı; ICMP engelleniyor olabilir."); return; }
        var avg = times.Average();
        var jitter = times.Count > 1
            ? times.Zip(times.Skip(1), (a, b) => Math.Abs(a - b)).Average()
            : 0;
        Write($"{label} özeti: ortalama {avg:F1} ms | jitter (ardışık fark ortalaması) {jitter:F1} ms | kayıp {lost}/20 (%{lost * 5})");
    }

    private async Task SpeedTest()
    {
        SetBusy(true, "Hız testi yapılıyor; mobil veri yerine Wi-Fi kullandığından emin ol…");
        Write("=== İNTERNET HIZ TESTİ ===");
        Write("Test Cloudflare hız test sunucusunu kullanır; sonuç sunucu ve anlık ağ yoğunluğundan etkilenir.");
        try
        {
            var url = "https://speed.cloudflare.com/__down?bytes=12000000";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            var sw = Stopwatch.StartNew();
            using var resp = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead);
            resp.EnsureSuccessStatusCode();
            await using var stream = await resp.Content.ReadAsStreamAsync();
            var buffer = new byte[64 * 1024];
            long total = 0;
            int read;
            while ((read = await stream.ReadAsync(buffer)) > 0) total += read;
            sw.Stop();
            var mbps = total * 8.0 / Math.Max(sw.Elapsed.TotalSeconds, 0.001) / 1_000_000.0;
            Write($"İndirme: {mbps:F2} Mbps ({total / 1_000_000.0:F2} MB / {sw.Elapsed.TotalSeconds:F1} sn)");
        }
        catch (Exception ex)
        {
            Write("İndirme testi başarısız: " + ex.Message);
        }

        try
        {
            var payload = new byte[4 * 1024 * 1024];
            Random.Shared.NextBytes(payload);
            using var content = new ByteArrayContent(payload);
            var sw = Stopwatch.StartNew();
            using var response = await http.PostAsync("https://speed.cloudflare.com/__up", content);
            response.EnsureSuccessStatusCode();
            sw.Stop();
            var mbps = payload.Length * 8.0 / Math.Max(sw.Elapsed.TotalSeconds, 0.001) / 1_000_000.0;
            Write($"Yükleme: {mbps:F2} Mbps (4 MB / {sw.Elapsed.TotalSeconds:F1} sn)");
        }
        catch (Exception ex)
        {
            Write("Yükleme testi sunucu/bağlantı nedeniyle tamamlanamadı: " + ex.Message);
        }
        Write("Hız testi yaklaşık ölçümdür. Daha tutarlı sonuç için diğer indirmeleri durdurup testi birkaç kez tekrarla.");
        SetBusy(false);
    }

    private async Task ScanLan()
    {
        var (_, gateway, local, prefix) = GetActiveNetwork();
        if (gateway == null || local == null) { Write("Aktif yerel ağ bulunamadı."); return; }
        if (prefix < 16 || prefix > 30) { Write($"Ağ maskesi /{prefix}; güvenli tarama için desteklenen aralık /16–/30 değil."); return; }

        var mask = prefix == 0 ? 0u : 0xFFFFFFFFu << (32 - prefix);
        uint ipNum = ToUInt(local);
        uint network = ipNum & mask;
        uint broadcast = network | ~mask;
        uint count = broadcast - network - 1;
        if (count > 1022) { Write($"Ağda {count} olası adres var. Bu sürüm en fazla 1022 adres tarar."); return; }

        SetBusy(true, $"Yerel ağ taranıyor ({count} adres)…");
        Write("=== YEREL AĞ TARAMASI ===");
        Write($"Ağ: {local}/{prefix}. Yalnızca kendi ağında kullan.");
        var found = new ConcurrentBag<(string ip, string method)>();
        var tasks = new List<Task>();
        for (uint n = network + 1; n < broadcast; n++)
        {
            var address = FromUInt(n);
            if (address.Equals(local)) continue;
            tasks.Add(Task.Run(async () =>
            {
                await scanLimit.WaitAsync();
                try
                {
                    using var p = new Ping();
                    var r = await p.SendPingAsync(address, 350);
                    if (r.Status == IPStatus.Success) found.Add((address.ToString(), "Ping"));
                }
                catch { }
                finally { scanLimit.Release(); }
            }));
        }
        await Task.WhenAll(tasks);
        var arp = await RunCommand("arp", "-a");
        var arpIps = ParseArpIps(arp);
        foreach (var ip in arpIps)
            if (!ip.Equals(local.ToString()) && !found.Any(x => x.ip == ip))
                found.Add((ip, "ARP önbelleği"));

        var results = found.Distinct().OrderBy(x => x.ip, StringComparer.Ordinal).ToList();
        Write($"Bulunan kayıt: {results.Count}");
        foreach (var item in results) Write($"{item.ip,-18} Kaynak: {item.method}");
        if (results.Count == 0) Write("Cihaz bulunamadı. Bazı cihazlar ping yanıtlamaz veya ARP önbelleğinde olmayabilir.");
        Write("Önemli: Bu liste kesin cihaz envanteri değildir; IP adresinden cihaz sahibini veya internet kullanım miktarını belirleyemez.");
        SetBusy(false, $"Tarama tamamlandı: {results.Count} ağ kaydı");
    }

    private static IEnumerable<string> ParseArpIps(string arp)
    {
        foreach (var line in arp.Split('\n'))
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && IPAddress.TryParse(parts[0], out var ip)
                && ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                yield return ip.ToString();
        }
    }

    private static uint ToUInt(IPAddress ip)
    {
        var b = ip.GetAddressBytes();
        return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
    }
    private static IPAddress FromUInt(uint value) =>
        new(new byte[] { (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value });

    private async Task FlushDns()
    {
        var answer = MessageBox.Show(
            "Windows DNS önbelleği temizlenecek. Bu işlem modem ayarlarını değiştirmez. Devam edilsin mi?",
            "DNS önbelleğini temizle", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;
        var result = await RunCommand("ipconfig", "/flushdns");
        Write("=== DNS ÖNBELLEĞİ ===");
        Write(result.Trim());
    }

    private void OpenRouter()
    {
        var (_, gateway, _, _) = GetActiveNetwork();
        if (gateway == null) { Write("Modem adresi bulunamadı."); return; }
        var url = "http://" + gateway.Address;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); Write("Modem paneli açılıyor: " + url); }
        catch (Exception ex) { Write("Modem paneli açılamadı: " + ex.Message); }
    }

    private static async Task<string> RunCommand(string file, string args)
    {
        try
        {
            using var p = new Process();
            p.StartInfo = new ProcessStartInfo(file, args) {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            p.Start();
            var stdout = await p.StandardOutput.ReadToEndAsync();
            var stderr = await p.StandardError.ReadToEndAsync();
            await p.WaitForExitAsync();
            return string.IsNullOrWhiteSpace(stdout) ? stderr : stdout;
        }
        catch (Exception ex) { return ex.Message; }
    }
}
