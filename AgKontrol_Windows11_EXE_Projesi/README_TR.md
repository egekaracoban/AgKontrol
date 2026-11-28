# Ağ Kontrol – Windows 11

Bu proje Windows 10/11 x64 için tek dosyalık EXE olarak derlenir. Uygulama .NET 8 Windows Forms kullanır.

## EXE alma – bilgisayardan
1. ZIP'i çıkar.
2. Windows'a .NET 8 SDK kur: https://dotnet.microsoft.com/download/dotnet/8.0
3. `build.bat` dosyasına çift tıkla.
4. EXE `dist\AgKontrol.exe` konumuna çıkar.

## EXE alma – GitHub Actions ile
1. GitHub'da yeni bir repository oluştur.
2. ZIP içindeki tüm dosya ve klasörleri (özellikle `.github`) deponun ana dizinine yükle.
3. Commit et. **Actions** sekmesindeki `Build Windows EXE` işlemi otomatik başlar.
4. İşlem tamamlanınca yeşil tikli çalıştırmayı aç.
5. **Artifacts** bölümünden `AgKontrol-Windows-x64` dosyasını indir, ZIP'i aç ve `AgKontrol.exe` dosyasını çalıştır.

## Özellikler
- Aktif ağ bağdaştırıcısı, IPv4, varsayılan ağ geçidi, DNS sunucuları ve Wi-Fi ayrıntıları.
- Modeme ve 1.1.1.1'e 20 ping, ortalama gecikme, ardışık ping farklarından yaklaşık jitter ve kayıp oranı.
- Cloudflare test uç noktasıyla yaklaşık indirme/yükleme testi.
- Yerel IPv4 ağında ping yanıtları ve Windows ARP önbelleğindeki cihaz kayıtlarını tarama.
- Kullanıcı onayıyla Windows DNS önbelleğini temizleme.
- Varsayılan ağ geçidinin modem yönetim sayfasını açma.

## Sınırlar ve gizlilik
- Program modem parolanı istemez, ağa izinsiz giriş yapmaz ve cihaz engellemez.
- Yerel tarama tüm cihazları garantiyle bulamaz; cihazlar ping'i engelleyebilir. ARP listesi yalnızca Windows'un bildiği kayıtları gösterir.
- Cihaz başına gerçek internet tüketimi modem desteklemedikçe ölçülemez.
- Program trafik içeriğini izlemez veya herhangi bir sunucuya rapor göndermez. Hız testi sırasında Cloudflare'a test verisi gönderip alır.
- DNS önbelleği temizleme dışında modem veya Windows ağ yapılandırmasını değiştirmez.
- Hız testi diğer indirmelerden, Wi-Fi sinyalinden ve test sunucusundan etkilenir. Sonuç yaklaşık değerdir.

Yalnızca kendi ağında kullan.
