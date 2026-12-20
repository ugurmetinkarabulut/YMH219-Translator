using System.Net;
using System.Text;
using Translator.Core;

if (args is ["--live"])
{
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    string output = await new CeviriServisi(http).CevirAsync("Good morning.", "en", "tr");
    Check(output.Contains("Günaydın", StringComparison.OrdinalIgnoreCase), $"Beklenmeyen gerçek çeviri: {output}");
    Console.WriteLine($"Canlı MyMemory çevirisi: {output}");
    return;
}

var iyi = new FakeHandler((request, _) =>
{
    string uri = request.RequestUri!.AbsoluteUri;
    Check(request.Method == HttpMethod.Get && uri.Contains("q=%C3%A7ay%20%26%20kahve") &&
          uri.Contains("langpair=tr%7Cen"), $"Beklenmeyen istek: {uri}");
    return Task.FromResult(Json("""{"responseStatus":"200","responseData":{"translatedText":"tea &amp; coffee"}}"""));
});
using var client = new HttpClient(iyi);
var servis = new CeviriServisi(client);

Check(await servis.CevirAsync("  çay & kahve  ", "tr", "en") == "tea & coffee", "Başarılı çeviri");
Console.WriteLine("Başarı, URL kodlama ve HTML çözme doğrulandı.");
await Red(() => servis.CevirAsync("  ", "tr", "en"), "metin yazın");
await Red(() => servis.CevirAsync("selam", "tr", "tr"), "farklı");
await Red(() => servis.CevirAsync("selam", "xx", "en"), "geçerli diller");
await Red(() => servis.CevirAsync(new string('ü', 251), "tr", "en"), "500");
Check(iyi.Calls == 1, "Hatalı girdi ağa çıkmamalı.");
Console.WriteLine("Boş metin, aynı/geçersiz dil ve UTF-8 sınırı doğrulandı.");

await Senaryo((_, _) => throw new HttpRequestException("offline"), "İnternet");
await Senaryo((_, token) => Beklet(token), "zaman aşımına", TimeSpan.FromMilliseconds(100));
await Senaryo((_, _) => Task.FromResult(Json("geçersiz")), "yanıtı okunamadı");
await Senaryo((_, _) => Task.FromResult(Json("{}")), "kullanılabilir");
await Senaryo((_, _) => Task.FromResult(Json("""{"responseStatus":429}""")), "sınırlandırdı");
await Senaryo((_, _) => Task.FromResult(Json("{}", HttpStatusCode.TooManyRequests)), "kullanım sınırı");
await Senaryo((_, _) => Task.FromResult(Json("{}", HttpStatusCode.BadGateway)), "HTTP 502");
Console.WriteLine("Ağ, zaman aşımı, bozuk JSON, eksik sonuç, kota ve HTTP hata akışları doğrulandı.");

static async Task<HttpResponseMessage> Beklet(CancellationToken token)
{
    await Task.Delay(Timeout.InfiniteTimeSpan, token);
    throw new InvalidOperationException("Bu satıra ulaşılamaz.");
}

static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
    new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

static async Task Senaryo(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler,
    string beklenen, TimeSpan? timeout = null)
{
    using var client = new HttpClient(new FakeHandler(handler)) { Timeout = timeout ?? TimeSpan.FromSeconds(3) };
    await Red(() => new CeviriServisi(client).CevirAsync("Good morning", "en", "tr"), beklenen);
}

static async Task Red(Func<Task<string>> action, string parca)
{
    try { await action(); }
    catch (CeviriHatasi ex)
    {
        Check(ex.Message.Contains(parca, StringComparison.OrdinalIgnoreCase), ex.Message);
        return;
    }
    throw new InvalidOperationException($"Hata bekleniyordu: {parca}");
}

static void Check(bool ok, string error)
{
    if (!ok) throw new InvalidOperationException(error);
}

sealed class FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> action) : HttpMessageHandler
{
    public int Calls { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Calls++;
        return action(request, cancellationToken);
    }
}
