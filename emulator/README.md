# GLOCK PvP Emulator Control

DarkOrbit 10.0 için modern, koyu Windows kontrol paneli. Kaynak kod ve derlenmiş uygulama birlikte verilmiştir.

Emülatörün panel çıktı akışı UTF-8 olarak yazılır; `bağlantı`, `çalışıyor` gibi Türkçe log mesajları panelde bozulmadan görünür.

Ana program `GLOCK PvP Emulator.exe` dosyasıdır. `DarkOrbit.Server.exe` görünmez arka plan motorudur; doğrudan açılmaz ve konsol penceresi üretmez.
Visual Studio'da çözümü açıp F5'e basıldığında ilk proje paneldir. Sunucu projesi yanlışlıkla doğrudan başlatılırsa da paneli bulup açar; konsol veya sunucu başlatma hatası göstermez.

## Hızlı çalıştırma

1. ZIP'in tamamını bir klasöre çıkarın.
2. `Run/GLOCK PvP Emulator.exe` uygulamasını açın. Windows'ta .NET Framework 4.8 kurulu olmalıdır.
3. Sol bölümde Game / Chat / Socket portlarıyla birlikte **Veritabanı** altındaki Sunucu/IP, MySQL Port, Kullanıcı, Parola ve Veritabanı Adı alanlarını doldurun.
4. Önce **Bağlantıyı Test Et** düğmesine basın. Başarılı sonucu canlı logda gördükten sonra **Ayarları Kaydet** ve **Başlat** düğmelerine basın. Başlat da aynı bağlantı ön kontrolünü otomatik yapar; başarısız bağlantıda sunucu süreci açılmaz ve gerçek MySQL hatası gösterilir.
5. Başlatma sırasında veritabanı yüklenir. Durum ancak üç gerçek dinleyici açıldıktan sonra **ÇALIŞIYOR** olur. Bağlantı hataları logda görünür.

Mevcut oyun veritabanı, oyun istemcisi ve CMS bu teslimata eklenmedi. Ranking için kendi web sunucunuzdaki çalışan endpoint gerekir. Önceki `Rank updated` yardımcı uygulamasını bu panelle aynı anda çalıştırmayın; panel restart ve cron işlerini kendi yönetir.

## Kontroller

| Kontrol | Gerçek davranış |
|---|---|
| Başlat | Ayrı DarkOrbit sürecini seçili üç portla başlatır. |
| Durdur | Kaynaktaki oyuncu kayıt / disconnect ve istasyon kayıt akışını çağırıp süreci kapatır. |
| Yeniden başlat | Durdurma tamamlandıktan sonra yeni emülatör süreci açar. |
| Online | `GameManager.GameSessions` içindeki oyunculu oturum sayısı; örnek/sahte değer değildir. |
| Uptime | Dinleyiciler hazır olduktan itibaren geçen süre. |
| RAM / CPU | Emülatör sürecinin çalışma belleği ve makinenin toplam işlemci kapasitesine göre kullanım yüzdesi. |
| Canlı log | Emülatör çıktıları, hatalar ve panel olayları; son 2.000 satır tutulur. |
| Filtre / Kopyala / Temizle | Metin ve tür filtresi; Kopyala görünen satırları panoya alır. Log alanında Ctrl+A/Ctrl+C ve sağ tık menüsüyle seçili, görünen veya tüm geçmiş kopyalanabilir. Temizle yalnızca panel geçmişini temizler. |
| Ranking | Aktifken, sunucu hazır olduğunda ve belirtilen dakika aralığında HTTP GET gönderir. Yalnızca başarılı HTTP yanıtı başarılı sayılır; bu, veritabanındaki ranking sonucunun doğrulandığı anlamına gelmez. |
| Zamanlı restart | Hazır olma zamanından itibaren belirtilen saat aralığında kayıtlı kapanış ve tekrar açılış yapar. |
| Çökme sonrası restart | Beklenmedik çıkıştan sonra 5, 10, 20, 40 ve 60 saniyelik beklemelerle en fazla 5 deneme. Beş dakika çalışabilen süreç hata sayacını yeniler. Durdur bekleyen denemeyi iptal eder. |
| Kapatınca tray | Pencerenin X düğmesi paneli sistem tepsisine gizler. Simgeye çift tıklama geri getirir. Tray menüsündeki Çıkış sunucuyu durdurur ve paneli kapatır. |
| Duyuru | Mevcut `GameManager.SendPacketToAll("0|A|STD|...")` protokolünü kullanır. |
| Sohbet mesajı | Mevcut `GameManager.SendChatSystemMessage` işlevini kullanır. |

Mesajlar 1–500 karakterdir. Protokol ayraçları `|`, `%`, `#` ve satır sonları kabul edilmez. Sunucu hazır değilken mesaj düğmeleri kapalıdır. Oyunculara gerçek teslimat, istemci bağlantıları olmadan sınanmadı.

Ayarlar `Run/control-settings.xml` dosyasına atomik olarak kaydedilir; önceki sürüm `.bak` dosyasında tutulur. Değişikliklerden sonra Ayarları Kaydet'e basın. Portlar sunucu çalışırken kilitlidir. Diğer kayıtlı otomasyon ayarları çalışan panelde uygulanır. Cron istekleri çakışmaz; 25 saniye zaman aşımı vardır. Sunucu durunca devam eden cron isteği iptal edilir.

Veritabanı parolası emülatörün okuyabilmesi için yalnızca yerel `control-settings.xml` ve `DarkOrbit.Server.exe.config` dosyalarında düz metin olarak saklanır. Teslimatı veya bu iki dosyayı paylaşırken parolayı temizleyin.

Durdurma 30 saniyeyi aşarsa panel hata gösterir ve süreci zorla öldürmez. Sunucunun komut okuyucusu artık veritabanı yüklemesinden önce ayrı iş parçacığında başlar; bağlantı veya yükleme sürerken Durdur komutu da işlenir. Logu kontrol edip tekrar Durdur'a basın. Çökme sırasında henüz kaydedilmemiş oyuncu verilerini panel geri getiremez.

## Kaynaktan derleme

- Visual Studio 2022 / Build Tools ve **.NET desktop development**, **.NET Framework 4.8 targeting pack** gerekir.
- Proje kökündeki `Build.ps1` dosyasını PowerShell ile çalıştırın. Sonuç `Run/` klasörüne çıkar.
- Alternatif: `GLOCK-Control.sln` dosyasını açıp F5'e basın. Çözümde panel ilk projedir ve emülatörü de derleyip yanına kopyalar.
- Mevcut DLL ve NuGet paketleri dahil edilmiştir. Özgün projedeki başka bir bilgisayara ait MySQL DLL yolu `Emulator/lib/MySql.Data.dll` olarak düzeltildi.
- Özgün hedef .NET Framework 4.6.1 idi; bu ortamdaki eksik targeting pack nedeniyle aynı framework ailesindeki 4.8'e taşındı. Oyun motoru başka bir platforma taşınmadı.
- İlk derlemede config kopyalanır; sonraki derlemeler `Run/DarkOrbit.Server.exe.config` içindeki bağlantı ayarlarınızı korur. Kaynak varsayılanları `Emulator/App.config` içindedir.

## Testler ve kapsam

`Tests/Run-Tests.ps1` yalıtılmış `work/smoke-tests` klasöründe derleme sonrası testleri çalıştırır. Gerçek bağlantı bilgilerini testte kullanmaz; başlangıç hata kontrolü için rastgele, geçersiz yerel MySQL kimliği oluşturur. Pencere yerleşimi görünmez test penceresinden çizilir.

Teslimatta 27 yalıtılmış kontrol geçti. Ayrıca bu bilgisayardaki gerçek XAMPP MySQL (`127.0.0.1:3306`, `darkorbit`) ile iki ardışık başlat–hazır–durdur döngüsü ve başlatma anında hızlı Durdur testi geçti; üçünde de çıkış kodu `0` oldu.

Oyuncu 25 için görülen `Unterminated string ... Path 'varp3M', position 512` hatasının nedeni `player_settings` tablosundaki JSON sütunlarının `VARCHAR(512)` olmasıydı. `display`, `window` ve `boundKeys` tam 512 karakterde kesilmişti. `Database/20260910_expand_player_settings_json.sql` bu alanları `TEXT` yapar. Bu çalışma ortamındaki tablo ve oyuncu 25 kaydı onarıldı; düzeltilmiş sürümle gerçek veritabanından `GetPlayer(25)` sonucu başarıyla alındı. İleride bozuk veya boş JSON görülürse giriş durdurulur; oyuncu numarası, alan adı, veri uzunluğu ve JSON hatası loglanır. Emülatör varsayılan ayar yüklemez ve veritabanı değerini değiştirmez.

Derleme başarılıdır. Özgün kaynakta kalan 7 adet kullanılmayan `catch` değişkeni uyarısı vardır. Bu ortamda çalışan MySQL/CMS ve bağlı oyun istemcisi bulunmadığından **oyuncuyla uçtan uca oyun, veritabanına oyuncu kaydı, istemcide duyuru görüntülenmesi ve gerçek ranking güncellemesi doğrulanmadı**. “Her koşulda hatasız” garantisi verilmez.

## Proje seçiminin kanıtı

RAR'ın proje yolları:

```text
Emulatorler/Kaynaklı Emulator/DarkOrbit 10.0/DarkOrbit.csproj
Rank updated/emulator-helper.csproj
```

Hedef, adı ve kaynak yolu açıkça **DarkOrbit 10.0** olan emülatördür; sıralamadaki onuncu klasör varsayımı yapılmadı. `Rank updated` bir oyun emülatörü değildir; kaynak kodunda eski sabit bir EXE yolunu izleyen restart ve saatlik HTTP cron yardımcısıdır. İşlevleri yeni panele alındı.

Tasarım referansı: `5841583958892679407.jpg`. Üst eylemler ve metrikler, solda kaydırılabilir ayarlar, sağda log ve altta mesaj gönderme yerleşimi korundu. Oyun UI dosyaları değiştirilmedi. Ayrıntılı dosya değişiklik listesi `CHANGES.txt` içindedir.
