# [Ziptiko](https://ziptiko.intactraven128.chatgpt.site) · Windows için dokuz araç

**[Tümünü indir · Windows x64 ZIP](https://github.com/ksrflexy/Flexy-Desktop/raw/29e236769061c40cd821ce4a7372ac66d30e0d72/downloads/Ziptiko-Windows-x64.zip)** &nbsp; · &nbsp; [Araçları tek tek incele](https://ziptiko.intactraven128.chatgpt.site/#araclar) &nbsp; · &nbsp; [SHA-256](../downloads/Ziptiko-SHA256.txt)

Windows 10 veya 11’in 64 bit sürümü ve .NET Framework 4.8 gerekir. ZIP’e sağ tıkla, **Tümünü ayıkla** seçeneğini kullan ve seçtiğin aracın klasöründeki `START.txt` dosyasını oku. Araçlar birbirinden bağımsız çalışır. Yönetici yetkisi gerekmez. Bu ön sürüm imzasızdır. Windows güvenlik ayarlarını açık tut.

## Hangi dosyayı açmalıyım?

Ziptiko, Flexy Desktop araçlarının yeni paket adı. 0.9.0 sürümünde uygulama başlıklarında ve EXE dosyalarında Flexy adını göreceksin. Aşağıdaki uygulama adları indirme sayfasına, dosya adları kullanım kılavuzuna gider.

| Araç | İşlev | Çalıştırılacak dosya |
| :-- | :-- | :-- |
| [Ziptiko Pulse](https://ziptiko.intactraven128.chatgpt.site/pulse/) | CPU, GPU ve RAM izleme | [FlexyMonitor.exe](Monitor.txt) |
| [Ziptiko Orbit](https://ziptiko.intactraven128.chatgpt.site/orbit/) | Windows kısayol çubuğu | [FlexyDock.exe](Dock.txt) |
| [Ziptiko Relay](https://ziptiko.intactraven128.chatgpt.site/relay/) | Yerel ağda dosya aktarımı | [FlexyConnect.exe](Connect.txt) |
| [Ziptiko Atlas](https://ziptiko.intactraven128.chatgpt.site/atlas/) | Disk alanı haritası | [FlexySpace.exe](Space.txt) |
| [Ziptiko Wave](https://ziptiko.intactraven128.chatgpt.site/wave/) | Uygulama ses mikseri | [FlexyAudio.exe](Audio.txt) |
| [Ziptiko Lens](https://ziptiko.intactraven128.chatgpt.site/lens/) | Uygulama ve dosya arama | [FlexyLauncher.exe](Launcher.txt) |
| [Ziptiko Gauge](https://ziptiko.intactraven128.chatgpt.site/gauge/) | RAM kullanan uygulamaları bulma | [FlexyMemory.exe](Memory.txt) |
| [Ziptiko Sweep](https://ziptiko.intactraven128.chatgpt.site/sweep/) | Geçici ve yinelenen dosyaları bulma | [FlexyCleaner.exe](Cleaner.txt) |
| [Ziptiko Trace](https://ziptiko.intactraven128.chatgpt.site/trace/) | HTTP ve JSON API testi | [FlexyApiStudio.exe](ApiStudio.txt) |

## Nereden başlamalı?

- **Relay** ile aynı özel ağdaki iki bilgisayar arasında dosya gönder. Alıcı davet oluşturup gönderene iletir. Gönderen dosyayı seçer ve daveti yapıştırır. Alıcı yalnızca beklediği dosyayı onaylamalıdır.
- **Trace** ile HTTPS ve yerel HTTP isteklerini dene. Yöntemi ve adresi seç, gerekirse JSON ve özel başlıkları ekle. Ctrl + Enter ile gönder. Sonuçta durum kodunu, süreyi ve yanıtı incele.
- **Orbit** ile masaüstüne kısayol çubuğu ekle. Uygulamaları sürükle, sağ tıkla ve otomatik gizlemeyi aç. Saate tıklayarak sistem bileşenini göster veya gizle.
- **Gauge** ile penceresi olan uygulamaları RAM kullanımına göre sırala. Önemli uygulamaları koru. Kapatma isteğinden önce çalışmalarını kaydet. Sonuç uygulamanın kararına bağlıdır.
- **Pulse** ile CPU, RAM, GPU, disk ve ağ geçmişini izle. Desteklenmeyen sayaçlarda çizgi görürsün.
- **Atlas** ile disk haritasında gez. Bir dosyaya çift tıklayarak Gezgin'de yerini aç.
- **Wave** ile aktif oturumların sesini ayarla. Ses aygıtını Windows ayarlarından değiştirip Yenile'ye bas.
- **Lens** için Alt + Space veya başlıkta görünen yedek kısayolu kullan. Esc uygulamayı küçültür.
- **Sweep** içinde yalnızca kullanmadığın dosyaları beklet. Geri yükleme mevcut dosyaların üzerine yazmaz. Bekletme alanındaki kalıcı silme geri alınamaz. Kopya taraması salt okunur.

Her aracın tercihleri kendi klasöründe tutulur. Uygulamaları kaldırmak için kapatıp ayıkladığın klasörleri sil. Yerel ayarları temizlemeden önce Sweep içindeki bekletilen dosyaları geri yükle.

## Dosyayı doğrula

İndirdiğin klasörde PowerShell aç. Aşağıdaki komutun sonucunu [sağlama listesiyle](../downloads/Ziptiko-SHA256.txt) karşılaştır.

```powershell
Get-FileHash .\Ziptiko-Windows-x64.zip -Algorithm SHA256
```
