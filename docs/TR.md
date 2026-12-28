# Flexy Desktop • Türkçe başlangıç rehberi

[Windows x64 paketini indir](https://github.com/ksrflexy/Flexy-Desktop/raw/refs/heads/main/downloads/Flexy-Desktop-Windows-x64.zip) ve **Tümünü ayıkla** seçeneğini kullan. Uygulamalar birbirinden bağımsızdır. Windows 10/11 x64 ve .NET Framework 4.8 gerekir. Yönetici olarak çalıştırma. Bu bir imzasız ön sürümdür. Güvenlik ayarlarını kapatma.

## Nereden başlamalı?

- [Connect](Connect.txt) ile aynı özel ağdaki iki bilgisayar arasında dosya gönder. Alıcı davet oluşturup gönderene iletir. Gönderen dosyayı seçer ve daveti yapıştırır. Alıcı yalnızca beklediği dosyayı onaylamalıdır.
- [API Studio](ApiStudio.txt) ile HTTPS ve yerel HTTP isteklerini dene. Yöntemi ve adresi seç, gerekirse JSON ve özel başlıkları ekle. Ctrl + Enter ile gönder. Sonuçta durum kodunu, süreyi ve yanıtı incele.
- [Dock](Dock.txt) ile masaüstüne kısayol çubuğu ekle. Uygulamaları sürükle, sağ tıkla ve otomatik gizlemeyi aç. Saate tıklayarak sistem bileşenini göster veya gizle.
- [Memory](Memory.txt) ile penceresi olan uygulamaları RAM kullanımına göre sırala. Önemli uygulamaları koru. Kapatma isteğinden önce çalışmalarını kaydet. Sonuç uygulamanın kararına bağlıdır.
- [Monitor](Monitor.txt) ile CPU, RAM, GPU, disk ve ağ geçmişini izle. Desteklenmeyen sayaçlarda çizgi görürsün.
- [Space](Space.txt) ile disk haritasında gez. Bir dosyaya çift tıklayarak Gezgin'de yerini aç.
- [Audio](Audio.txt) ile aktif oturumların sesini ayarla. Ses aygıtını Windows ayarlarından değiştirip Yenile'ye bas.
- [Launcher](Launcher.txt) için Alt + Space veya başlıkta görünen yedek kısayolu kullan. Esc uygulamayı küçültür.
- [Cleaner](Cleaner.txt) içinde yalnızca kullanmadığın dosyaları beklet. Geri yükleme mevcut dosyaların üzerine yazmaz. Bekletme alanındaki kalıcı silme geri alınamaz. Kopya taraması salt okunur.

Her aracın tercihleri kendi klasöründe tutulur. Uygulamaları kaldırmak için kapatıp ayıkladığın klasörleri sil. Yerel ayarları temizlemeden önce Cleaner içindeki bekletilen dosyaları geri yükle.

## Dosyayı doğrula

İndirdiğin klasörde PowerShell aç. Aşağıdaki komutun sonucunu [sağlama listesiyle](../downloads/SHA256SUMS.txt) karşılaştır.

```powershell
Get-FileHash .\Flexy-Desktop-Windows-x64.zip -Algorithm SHA256
```
