# Kurye Kargo Rota Planlayıcısı

İstanbul yol ağı üzerinde çalışan, kuryenin paketleri **alış → teslim** sırasına uyarak en kısa mesafeyle toplayıp dağıtmasını sağlayan bir masaüstü uygulamasıdır. Veri yapıları ve algoritmalar dersi için dönem projesi olarak geliştirilmiştir.

Uygulama, OpenStreetMap verisinden İstanbul'un araç yollarını okuyup bir graf oluşturur. Kullanıcı paketlerin alış ve teslim koordinatlarını girer, uygulama Dijkstra algoritmasıyla rotayı hesaplar ve haritaya çizer.

## Özellikler

- OpenStreetMap (`.osm.pbf`) dosyasından yol ağını okuma (tek yön, dönel kavşak, erişim kısıtı kontrolleriyle)
- Yaklaşık 1.8 milyon düğüm ve 3.5 milyon kenarlık İstanbul grafı
- Hazır grafı ikili dosyaya kaydetme, sonraki açılışlarda saniyeler içinde yükleme
- Paket ekleme (koordinatla), listeleme ve silme
- Koordinattan otomatik adres bulma (mahalle / ilçe)
- Dijkstra ile en kısa yol hesabı ve yolu harita üzerinde çizme
- Çok paketli rota planı: her paketin alışı, teslimatından önce yapılır
- WPF arayüz ve Leaflet haritası

## Kullanılan Teknolojiler ve Kütüphaneler

| Teknoloji | Kullanım amacı |
|---|---|
| C# / .NET, WPF | Masaüstü uygulaması ve arayüz |
| [OsmSharp](https://github.com/OsmSharp/core) | `.osm.pbf` dosyasını okuma |
| Microsoft WebView2 | Uygulama içinde harita sayfasını gösterme |
| [Leaflet](https://leafletjs.com/) 1.9.4 | Harita, işaretçiler ve rota çizgisi |
| OpenStreetMap | Harita karoları ve yol verisi |
| Nominatim API | Koordinattan adres bulma (reverse geocoding) |
| System.Text.Json | Adres yanıtı ve C# ↔ harita veri alışverişi |

## Veri Yapıları ve Algoritmalar

### Graf: CSR (Compressed Sparse Row)

Yol ağı, her düğüm için ayrı liste tutan klasik adjacency list yerine **dizi tabanlı bir adjacency list (CSR)** olarak saklanır:

```
Offsets[u] .. Offsets[u+1]   →  u düğümünün kenarlarının Targets/Weights içindeki aralığı
Targets[k]                   →  kenarın gittiği düğüm
Weights[k]                   →  kenar uzunluğu (metre, Haversine ile hesaplanır)
```

Düğüm koordinatları `Lat[]` ve `Lon[]` dizilerinde tutulur. OSM düğüm kimlikleri (64 bit), yükleme sırasında `0..V-1` aralığına çevrilir.

### Dijkstra (en kısa yol)

- Öncelik kuyruğu olarak min-heap tabanlı `PriorityQueue` kullanılır.
- Tek hedef yerine **birden çok hedef** alır: tüm hedefler bulunduğunda durur.
- Yol, `prev[]` dizisinden geriye doğru okunur.
- Tek yönlü yollar ve dönel kavşaklar kenar yönlerine yansıtılmıştır.

### Rota Planlama (Greedy)

Kurye bulunduğu noktadan başlar ve her adımda gidilebilecek duraklar arasından **en yakın olanı** seçer:

1. Henüz alınmamış paketlerin alış noktaları ve alınmış ama teslim edilmemiş paketlerin teslim noktaları aday olur.
2. Tek bir Dijkstra çalıştırılarak tüm adaylara olan mesafe bulunur.
3. En yakın aday seçilir, oraya giden gerçek yol rotaya eklenir.
4. Tüm paketler teslim edilene kadar tekrarlanır.

Bu yöntem her zaman global olarak en kısa sırayı vermeyebilir, ancak hızlı ve gerçekçi sonuçlar üretir.

### Stack

Dijkstra'nın bulduğu yol `prev[]` zincirinde hedeften başlangıca doğru ilerler. Yolu başlangıçtan hedefe doğru sıraya dizmek için düğümler bir **Stack**'e atılıp çıkarılır.

### En Yakın Düğüm

Kullanıcının girdiği koordinat, grafın en yakın düğümüne eşlenir (Dünya'nın eğriliği için boylam farkı `cos(enlem)` ile ölçeklenir).

## Bellek Optimizasyonu

İlk sürümde her yol parçası için nesne tabanlı `Dictionary<long, List<Edge>>` yapısı kullanılıyordu ve yükleme sırasında **yaklaşık 1.6 GB RAM** harcanıyordu (PBF dosyası yalnızca ~140 MB). Yapılan iyileştirmeler:

| Sorun | Çözüm |
|---|---|
| Her OSM düğümü ve her `Way` bellekte tutuluyordu | İki geçişli okuma: önce yollar, sonra yalnızca yollarda kullanılan düğümlerin koordinatları |
| Yol olmayan `Way`'ler (bina, sınır vb.) grafa giriyordu | `highway` etiketine göre filtreleme |
| Her kenar için ayrı nesne, her düğüm için ayrı `List` | CSR dizileri (`int[]`, `float[]`) |
| 64 bit OSM kimlikleri ile sözlük araması | `0..V-1` arası `int` indeksler |
| Her açılışta PBF'nin yeniden okunması | Hazır grafı ikili dosyaya (`istanbul.graph`) kaydetme |

Sonuç olarak graf yaklaşık **60 MB** yer kaplar; uygulamanın toplam bellek kullanımı (WPF ve WebView2 dahil) yaklaşık **234 MB** düzeyindedir.

## Zaman ve Uzay Karmaşıklığı

`V`: düğüm sayısı, `E`: kenar sayısı, `k`: paket sayısı, `L`: bulunan yoldaki düğüm sayısı

| İşlem | Zaman | Uzay |
|---|---|---|
| PBF'den graf oluşturma | O(M + E), M: PBF'deki eleman sayısı (iki geçiş) | O(V + E) |
| Graf dosyadan yükleme | O(V + E) | O(V + E) |
| Bir düğümün komşularını gezme (CSR) | O(derece) | O(1) |
| Dijkstra | O((V + E) log V) | O(V) |
| En yakın düğümü bulma (lineer tarama) | O(V) | O(1) |
| Yolu Stack ile sıraya dizme | O(L) | O(L) |
| Greedy rota planı (2k adım) | O(k · (V + E) log V + k²) | O(V + k) |

> Diğer veri yapılarının (AVL, sıralama, Queue vb.) tabloları ilgili bölümler eklendikçe tamamlanacaktır.

## Proje Yapısı

```
├── OsmGraphLoader.cs     PBF dosyasını okuyup CSR grafı oluşturur
├── Graph.cs              CsrGraph veri yapısı
├── GraphSerializer.cs    Grafı ikili dosyaya kaydetme / yükleme
├── Dijkstra.cs           En kısa yol algoritması
├── RoutePlanner.cs       Greedy rota planı, en yakın düğüm, Stack ile yol çıkarma
├── MainWindow.xaml(.cs)  Arayüz, paket yönetimi, rota butonu
└── map.html              Leaflet haritası, işaretçiler ve rota çizimi
```

## Kurulum ve Çalıştırma

1. Depoyu klonlayın ve çözümü Visual Studio'da açın.
2. İstanbul araç yollarını içeren PBF dosyasını şu konuma koyun:
   ```
   Data/Extracted/istanbul_arac_yollari.osm.pbf
   ```
3. `map.html` dosyasının özelliklerinde **Copy to Output Directory** değerini *Copy always* yapın.
4. Projeyi derleyip çalıştırın.

İlk açılışta graf PBF dosyasından üretilir ve `Data/istanbul.graph` olarak kaydedilir (birkaç dakika sürebilir). Sonraki açılışlar bu dosyadan yapılır ve çok hızlıdır. PBF dosyasını ya da yükleme mantığını değiştirirseniz `istanbul.graph` dosyasını silin.

## Kullanım

1. **+ Paket Ekle** butonuna basın, alış ve teslim koordinatlarını `enlem boylam` biçiminde (araya tek boşluk koyarak) girin. Örnek: `41.0430 29.0075`
2. Paketler listede ve haritada (mavi: alış, kırmızı: teslim) görünür. Silmek için listeden pakete çift tıklayın.
3. **Rota Hesapla** butonuna basın. Rota haritada çizilir, durak sırası ve toplam mesafe bir pencerede gösterilir.

Örnek deneme koordinatları:

| Paket | Alış | Teslim |
|---|---|---|
| 1 | `41.0430 29.0075` | `41.0820 29.0110` |
| 2 | `41.0256 28.9744` | `41.0086 28.9802` |
| 3 | `41.0170 28.9710` | `41.0602 28.9877` |

## Ekip

| Öğrenci No | Ad Soyad |
|---|---|
| 25120205016 | Özgür Yiğit ORUÇ |
| 25120205006 | Ceren DELEN |

## Veri Kaynağı ve Atıf

Harita ve yol verisi © [OpenStreetMap katkıcıları](https://www.openstreetmap.org/copyright) ([ODbL](https://opendatacommons.org/licenses/odbl/) lisansı).
