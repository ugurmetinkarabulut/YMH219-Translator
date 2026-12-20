# YMH219-Translator

C# ve Windows Forms ile çok dilli çeviri. Kaynak ve hedef dili seçip metin yazın; uygulama MyMemory'ye istek gönderir ve çeviriyi formda gösterir.

## Teknolojiler

- .NET 10, Windows Forms, Visual Studio (.NET masaüstü geliştirme iş yükü)
- `HttpClient`, `async/await`, `System.Text.Json`; ek NuGet paketi veya API anahtarı yok
- [MyMemory API](https://mymemory.translated.net/doc/spec.php) ve [kullanım sınırları](https://mymemory.translated.net/doc/usagelimits.php)

## Çalıştırma

Windows'ta Visual Studio ile `YMH219-Translator.slnx` dosyasını açıp başlangıç projesi olarak `Translator.App` seçin. Ya da .NET 10 SDK ile:

```powershell
dotnet run --project src/Translator.App
```

Örnek: kaynak İngilizce, hedef Türkçe, metin `Good morning.`. **Çevir** düğmesine basın.

## Özellikler ve sınırlar

Altı dil seçilebilir. Metin 500 UTF-8 baytına kadar kabul edilir. Beklerken yalnızca Çevir düğmesi pasifleşir; form yanıt vermeye devam eder. Aynı dil, boş metin, kota, bağlantı ve servis hataları açıklayıcı durum mesajı verir. İnternet gerekir; anonim servis kotası ve çeviri kalitesi MyMemory'ye bağlıdır. Girilen metin MyMemory'ye gönderilir, uygulama geçmiş kaydetmez; kişisel veya gizli bilgi girmeyin.

## Ekran görüntüleri

Windows'ta alınacak iki gerçek ekran görüntüsü: başarılı çeviri ve ağ kapalıyken gösterilen hata. Bunlar Windows doğrulamasından sonra eklenecek.

## Kontrol ve kısa anlatım

```sh
dotnet run --project tests/Translator.Check
dotnet run --project tests/Translator.Check -- --live
```

İlk komut ağ kullanmadan geçerli/hatalı girdiyi, zaman aşımını, HTTP ve JSON hatalarını test eder. İkinci komut yalnızca “Good morning.” örneğini gerçek API'ye gönderir. Form girdileri alır; `CeviriServisi.CevirAsync` önce girdi kontrolü yapar, sonra sorguyu kodlar ve `HttpClient` ile gönderir. JSON içindeki `responseData.translatedText` formdaki sonuç kutusuna yazılır. Beklerken `await` arayüzü engellemez.

## Öğrenci

Uğur Metin Karabulut

Öğrenci numarası: 250541103
