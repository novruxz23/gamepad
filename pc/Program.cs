using System.Net.NetworkInformation;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets.Xbox360;

var keyFile = Path.Combine(AppContext.BaseDirectory, "key.txt");
if (!File.Exists(keyFile)) File.WriteAllText(keyFile, Convert.ToHexString(RandomNumberGenerator.GetBytes(4)));
var key = File.ReadAllText(keyFile).Trim();

ViGEmClient client;
try { client = new ViGEmClient(); }
catch { Console.WriteLine("ViGEmBus surucusu yok: github.com/nefarius/ViGEmBus/releases"); Console.ReadLine(); return; }

var buttons = new Dictionary<string, Xbox360Button> {
  ["a"]=Xbox360Button.A, ["b"]=Xbox360Button.B, ["x"]=Xbox360Button.X, ["y"]=Xbox360Button.Y,
  ["up"]=Xbox360Button.Up, ["down"]=Xbox360Button.Down, ["left"]=Xbox360Button.Left, ["right"]=Xbox360Button.Right,
  ["lb"]=Xbox360Button.LeftShoulder, ["rb"]=Xbox360Button.RightShoulder, ["ls"]=Xbox360Button.LeftThumb,
  ["rs"]=Xbox360Button.RightThumb, ["start"]=Xbox360Button.Start, ["back"]=Xbox360Button.Back, ["guide"]=Xbox360Button.Guide };

var app = WebApplication.CreateBuilder(args).Build();
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(5) });
app.MapGet("/", () => Results.Stream(typeof(Program).Assembly.GetManifestResourceStream("index.html")!, "text/html; charset=utf-8"));
app.Map("/ws", async ctx => {
  if (ctx.Request.Query["k"] != key || !ctx.WebSockets.IsWebSocketRequest) { ctx.Response.StatusCode = 403; return; }
  using var ws = await ctx.WebSockets.AcceptWebSocketAsync();
  var pad = client.CreateXbox360Controller();
  pad.AutoSubmitReport = false;
  var gate = new SemaphoreSlim(1);
  pad.FeedbackReceived += async (_, e) => {
    await gate.WaitAsync();
    try { await ws.SendAsync(Encoding.UTF8.GetBytes($"{{\"r\":{Math.Max(e.LargeMotor, e.SmallMotor)}}}"), WebSocketMessageType.Text, true, default); }
    catch { }
    finally { gate.Release(); }
  };
  pad.Connect();
  Console.WriteLine("Telefon baglandi");
  var buf = new byte[1024];
  try {
    while (true) {
      var res = await ws.ReceiveAsync(buf, ctx.RequestAborted);
      if (res.MessageType == WebSocketMessageType.Close) break;
      try {
        using var doc = JsonDocument.Parse(buf.AsMemory(0, res.Count));
        var d = doc.RootElement;
        double N(string n) => Math.Clamp(d.GetProperty(n).GetDouble(), -1, 1);
        var down = d.GetProperty("b").EnumerateArray().Select(x => x.GetString()).ToHashSet();
        foreach (var (name, button) in buttons) pad.SetButtonState(button, down.Contains(name));
        pad.SetSliderValue(Xbox360Slider.LeftTrigger, (byte)(Math.Max(0, N("lt")) * 255));
        pad.SetSliderValue(Xbox360Slider.RightTrigger, (byte)(Math.Max(0, N("rt")) * 255));
        pad.SetAxisValue(Xbox360Axis.LeftThumbX, (short)(N("lx") * 32767));
        pad.SetAxisValue(Xbox360Axis.LeftThumbY, (short)(N("ly") * 32767));
        pad.SetAxisValue(Xbox360Axis.RightThumbX, (short)(N("rx") * 32767));
        pad.SetAxisValue(Xbox360Axis.RightThumbY, (short)(N("ry") * 32767));
        pad.SubmitReport();
      } catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { }
    }
  }
  catch (Exception ex) when (ex is WebSocketException or OperationCanceledException) { }
  finally { pad.Disconnect(); Console.WriteLine("Telefon ayrildi"); }
});

foreach (var ip in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up)
    .SelectMany(n => n.GetIPProperties().UnicastAddresses)
    .Where(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && a.Address.ToString() != "127.0.0.1"))
  Console.WriteLine($"Telefona yaz:  http://{ip.Address}:8000/?k={key}");
app.Run("http://0.0.0.0:8000");
