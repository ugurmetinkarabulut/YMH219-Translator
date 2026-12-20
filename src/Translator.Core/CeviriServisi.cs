using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Translator.Core;

public sealed class Dil
{
    public string Kod { get; }
    public string Ad { get; }

    public Dil(string kod, string ad)
    {
        Kod = kod;
        Ad = ad;
    }

    public override string ToString()
    {
        return Ad;
    }
}

public sealed class CeviriHatasi : Exception
{
    public CeviriHatasi(string mesaj, Exception? neden = null) : base(mesaj, neden)
    {
    }
}

public sealed class CeviriServisi
{
    public const int EnCokBayt = 500;
    private readonly HttpClient istemci;

    public CeviriServisi(HttpClient istemci)
    {
        this.istemci = istemci;
    }

    public static IReadOnlyList<Dil> Diller { get; } = Array.AsReadOnly(new[]
    {
        new Dil("tr", "Türkçe"), new Dil("en", "İngilizce"), new Dil("de", "Almanca"),
        new Dil("fr", "Fransızca"), new Dil("es", "İspanyolca"), new Dil("it", "İtalyanca")
    });

    public async Task<string> CevirAsync(string metin, string kaynak, string hedef, CancellationToken iptal = default)
    {
        metin = metin.Trim();
        if (metin.Length == 0) throw new CeviriHatasi("Çevrilecek bir metin yazın.");
        if (kaynak == hedef) throw new CeviriHatasi("Kaynak ve hedef dil farklı olmalıdır.");
        if (!DilGecerliMi(kaynak) || !DilGecerliMi(hedef))
            throw new CeviriHatasi("Listeden geçerli diller seçin.");
        if (Encoding.UTF8.GetByteCount(metin) > EnCokBayt)
            throw new CeviriHatasi("Metin 500 UTF-8 baytını aşamaz. Metni kısaltın.");

        // Özel karakterler sorgu parametresini bozmamalı.
        string q = Uri.EscapeDataString(metin);
        string diller = Uri.EscapeDataString($"{kaynak}|{hedef}");
        string adres = $"https://api.mymemory.translated.net/get?q={q}&langpair={diller}";

        try
        {
            using var yanit = await istemci.GetAsync(adres, iptal).ConfigureAwait(false);
            if (yanit.StatusCode == HttpStatusCode.TooManyRequests)
                throw new CeviriHatasi("Servisin kullanım sınırı doldu. Daha sonra yeniden deneyin.");
            if (!yanit.IsSuccessStatusCode)
                throw new CeviriHatasi($"Çeviri servisi isteği tamamlayamadı (HTTP {(int)yanit.StatusCode}).");

            string json = await yanit.Content.ReadAsStringAsync(iptal).ConfigureAwait(false);
            var sonuc = JsonSerializer.Deserialize<ServisYaniti>(json);
            if (sonuc != null && (sonuc.Durum == 429 || sonuc.Durum == 403))
                throw new CeviriHatasi("Servis isteği sınırlandırdı. Daha sonra yeniden deneyin.");
            if (sonuc == null || sonuc.Durum != 200 || string.IsNullOrWhiteSpace(sonuc.Veri?.Ceviri))
                throw new CeviriHatasi("Servis kullanılabilir bir çeviri döndürmedi.");

            return WebUtility.HtmlDecode(sonuc.Veri.Ceviri);
        }
        catch (OperationCanceledException ex) when (!iptal.IsCancellationRequested)
        {
            throw new CeviriHatasi("Çeviri zaman aşımına uğradı. Yeniden deneyin.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new CeviriHatasi("Servise ulaşılamadı. İnternet bağlantınızı kontrol edin.", ex);
        }
        catch (JsonException ex)
        {
            throw new CeviriHatasi("Çeviri servisinin yanıtı okunamadı.", ex);
        }
    }

    private static bool DilGecerliMi(string kod)
    {
        foreach (Dil dil in Diller)
        {
            if (dil.Kod == kod) return true;
        }

        return false;
    }

    private sealed class ServisYaniti
    {
        [JsonPropertyName("responseStatus"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int Durum { get; set; }

        [JsonPropertyName("responseData")]
        public CeviriVerisi? Veri { get; set; }
    }

    private sealed class CeviriVerisi
    {
        [JsonPropertyName("translatedText")]
        public string? Ceviri { get; set; }
    }
}
