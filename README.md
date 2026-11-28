# Not Defteri (Dosya İşlemleri + Serileştirme)

Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevi.
Notları bilgisayarda kalıcı olarak saklayan bir Windows Forms not defteri. Notlar `Not` sınıfı ve `List<Not>`
koleksiyonuyla yönetilir, **JSON** biçiminde serileştirilerek dosyaya yazılır ve uygulama açıldığında **otomatik geri yüklenir**.

## Kullanılan Teknolojiler
- C# / .NET 10, Windows Forms
- `System.IO`: `File`, `Directory`, `Path`, `StreamReader`, `StreamWriter`
- `System.Text.Json` (`JsonSerializer`) → ana kayıt biçimi
- `System.Xml.Serialization` (`XmlSerializer`) → XML dışa/içe aktarma
- `RichTextBox` (RTF) → zengin metin biçimlendirme
- GDI+ ile kendi çizdiğimiz (owner-draw) kart görünümlü not listesi
- Harici NuGet paketi kullanılmamıştır.

## Özellikler
**Zorunlu**
- Başlık + içerikten oluşan not **ekleme, listeleme, düzenleme, silme**
- Notlar `%AppData%\YMH219-NotepadApp\notlar.json` dosyasına **JSON olarak serileştirilir**, açılışta **otomatik yüklenir**
- Seçili notu **düz metin (.txt) olarak dışa aktarma**
- **Kaydet / Yükle** işlemleri ve hata yönetimi:
  - Dosya yoksa (ilk açılış) → boş defterle başlar, durum çubuğunda bilgi verir
  - Dosya **bozuksa** → üzerine yazmadan önce `notlar.bozuk_<tarih>.json` olarak **yedekler**, kullanıcıyı uyarır
  - Okuma/yazma izni yoksa → anlaşılır hata mesajı
  - Kayıt önce geçici dosyaya yazılır, sonra asıl dosyanın yerine konur (yazma yarıda kesilirse eski dosya bozulmaz)
- Her notun **oluşturma** ve **son düzenleme** tarihi tutulur ve gösterilir

**İsteğe bağlı geliştirmelerin tamamı**
- 🔍 **Arama/filtreleme:** başlık, içerik veya kategoriye göre anlık arama
- 💾 **Otomatik kaydetme:** her ekleme/düzenleme/silme sonrası dosyaya yazılır (Ayarlar menüsünden kapatılabilir)
- 🏷️ **Kategori desteği:** nota kategori verme ve kategoriye göre filtreleme
- ✍️ **Zengin metin:** kalın, italik, altı çizili, üstü çizili, yazı boyutu, yazı rengi, fosforlu vurgulama,
  madde işaretli liste, sola/orta/sağa hizalama, biçimi temizle

**Modern arayüz**
- 🃏 **Kart görünümlü not listesi:** başlık, içerikten önizleme, renkli kategori etiketi ve "5 dk önce", "dün 14:20" gibi göreli tarih
- 🌙 **Koyu / açık tema** (Ctrl+T); seçim `ayarlar.json` dosyasında saklanır, Windows başlık çubuğu da koyulaşır
- 📌 **Notu sabitleme:** sabitlenen notlar listede hep en üstte
- 🎨 **Not renkleri:** 6 renk etiketi; kartın solunda renkli şerit olarak görünür
- 🗑️ **Çöp kutusu:** silinen not önce çöpe gider; **geri yüklenebilir**, kalıcı silinebilir, çöp kutusu boşaltılabilir
- ↕️ **Sıralama:** son düzenlenen, en yeni, en eski, başlığa göre (A-Z)
- 🔢 **Sayaç:** kelime, karakter ve tahmini okuma süresi
- Sağ tık menüsü (sabitle, renk, dışa aktar, çöpe taşı), Delete tuşu ile silme, F1 ile kısayol listesi

**Ek olarak**
- Tüm notları **JSON veya XML** olarak dışa aktarma ve **içe aktarma** (aynı notlar tekrar eklenmez)
- Kaydedilmemiş değişiklik uyarısı (başka nota geçerken veya çıkarken); pencere başlığında `*` işareti
- Elle bozulmuş dosyalara karşı veri doğrulama (boş başlık, eksik alan, tekrarlanan Id)
- Eski sürümün kayıt dosyaları sorunsuz açılır (yeni alanlar varsayılan değer alır)
- Klavye kısayolları: Ctrl+N yeni not, Ctrl+S kaydet, Ctrl+E .txt dışa aktar, Ctrl+F ara, Ctrl+P sabitle,
  Ctrl+L liste, Ctrl+T tema, Ctrl+1/2 Notlar/Çöp, F5 yeniden yükle

## Sınıf Yapısı
| Sınıf | Görevi |
|---|---|
| `Not` | Tek not: Id, başlık, içerik (düz + RTF), kategori, renk, sabitleme, çöp durumu, tarihler; doğrulama, arama, önizleme |
| `NotDeposu` | `List<Not>` koleksiyonunu yönetir: ekle, güncelle, sabitle, renklendir, çöpe taşı, geri yükle, sil, filtrele, sırala |
| `NotRengi`, `NotGorunumu`, `NotSiralama` | Renk etiketi, görünüm (Notlar / Çöp) ve sıralama türleri (`enum`) |
| `NotDosyasi` | Dosyaya yazılan kök nesne (sürüm, kayıt tarihi, not listesi) |
| `NotKaydedici` | **Soyut** sınıf: dosyaya güvenli yazma, okuma, veri doğrulama (Template Method) |
| `JsonNotKaydedici` | `NotKaydedici`'den türer; `System.Text.Json` ile serileştirme |
| `XmlNotKaydedici` | `NotKaydedici`'den türer; `XmlSerializer` ile serileştirme |
| `NotDosyasiBozukException` | Dosya okunabildi ama içeriği geçersiz olduğunda fırlatılan özel hata |
| `TxtDisaAktarici` | Notu .txt olarak `StreamWriter` ile yazma |
| `Ayarlar`, `AyarDeposu` | Tema, sıralama ve otomatik kaydetme ayarları; `ayarlar.json` dosyasına JSON olarak kaydedilir |
| `Tema`, `TemaRenkTablosu` | Açık/koyu renk paletleri (`record`); menü ve araç çubuklarının renk tablosu (`ProfessionalColorTable`'dan türer) |
| `NotListesi` | `ListBox`'tan türeyen, kartları kendisi çizen liste (owner-draw, fare üstü vurgusu) |
| `NotKartiCizici` | Tek bir not kartını GDI+ ile çizer (renk şeridi, başlık, önizleme, kategori, tarih) |
| `RenkDugmesi` | `Control`'den türeyen yuvarlak renk seçme butonu |
| `TarihYardimcisi`, `RtfRenkDuzeltici` | Göreli tarih metni; tema değişince RTF içindeki yazı rengini uyarlama |
| `MainForm` | Arayüz, menüler, tema uygulama ve olayların bağlanması |

## Kurulum ve Çalıştırma
1. Depoyu klonlayın:
   ```
   git clone https://github.com/YasirCelikStack/YMH219-NotepadApp.git
   ```
2. `YMH219-NotepadApp.slnx` dosyasını Visual Studio 2026 ile açın (.NET 10 SDK gerekir).
3. `F5` ile çalıştırın.
4. Notların saklandığı klasörü görmek için: **Dosya → Veri Klasörünü Aç**.

## Örnek Kayıt Dosyası (notlar.json)
```json
{
  "Surum": 2,
  "KayitTarihi": "2026-11-28T01:10:00+03:00",
  "Notlar": [
    {
      "Id": "3f2b0c5e-8a1d-4c7e-9b52-1d2e3f4a5b6c",
      "Baslik": "Alışveriş listesi",
      "Icerik": "Süt, ekmek, yumurta",
      "IcerikRtf": "{\\rtf1 ...}",
      "Kategori": "Kişisel",
      "OlusturmaTarihi": "2026-11-28T00:55:12+03:00",
      "DuzenlemeTarihi": "2026-11-28T01:05:40+03:00",
      "Sabitlendi": true,
      "Renk": "Yesil",
      "Silindi": false,
      "SilinmeTarihi": null
    }
  ]
}
```

## Ekran Görüntüleri
![Ana ekran](screenshots/anaekran.png)
![Arama ve kategori](screenshots/arama.png)

## Bilinen Sınırlamalar / Geliştirme Notları
- Notlar tek bir yerel dosyada tutulur; bulut eşitleme veya çoklu kullanıcı desteği yoktur.
- Biçimlendirme RTF olarak saklanır; .txt dışa aktarmada biçim (kalın/italik) kaybolur.
- Resim veya ek dosya eklenemez.

## Geliştiren
- Ad Soyad: Muhammet Yasir Çelik
- Öğrenci No: 250542010
