namespace NotepadApp
{
    /// <summary>
    /// Notları bellekte List&lt;Not&gt; koleksiyonunda yönetir: ekle, güncelle, sabitle, renklendir,
    /// çöpe taşı, geri yükle, kalıcı sil, ara, filtrele, sırala.
    /// Dosya işleriyle ilgilenmez; bu iş NotKaydedici sınıflarındadır.
    /// </summary>
    public class NotDeposu
    {
        private readonly List<Not> _notlar = new();

        public IReadOnlyList<Not> Notlar => _notlar;

        /// <summary>Çöp kutusu dahil tüm notların sayısı.</summary>
        public int Sayi => _notlar.Count;

        /// <summary>Çöp kutusunda olmayan notların sayısı.</summary>
        public int AktifSayi => _notlar.Count(n => !n.Silindi);

        public int CopSayi => _notlar.Count(n => n.Silindi);

        /// <summary>Son dosya kaydından sonra değişiklik oldu mu?</summary>
        public bool KaydedilmemisDegisiklikVar { get; private set; }

        /// <summary>Koleksiyon değişti (ekleme, güncelleme, silme, yükleme...).</summary>
        public event Action? Degisti;

        public Not Ekle(string baslik, string icerik, string icerikRtf, string kategori)
        {
            var notu = new Not(baslik, icerik, icerikRtf, kategori);
            _notlar.Add(notu);
            DegisiklikOldu();
            return notu;
        }

        public void Guncelle(Not notu, string baslik, string icerik, string icerikRtf, string kategori)
        {
            DepodaOlmali(notu);
            notu.Guncelle(baslik, icerik, icerikRtf, kategori);
            DegisiklikOldu();
        }

        public void SabitlemeAyarla(Not notu, bool sabit)
        {
            DepodaOlmali(notu);
            if (notu.Sabitlendi == sabit) return;
            notu.Sabitlendi = sabit;
            DegisiklikOldu();
        }

        public void RenkAyarla(Not notu, NotRengi renk)
        {
            DepodaOlmali(notu);
            if (notu.Renk == renk) return;
            notu.Renk = renk;
            DegisiklikOldu();
        }

        /// <summary>Notu çöp kutusuna taşır (silinmez, geri yüklenebilir).</summary>
        public void CopeTasi(Not notu)
        {
            DepodaOlmali(notu);
            notu.Silindi = true;
            notu.SilinmeTarihi = DateTime.Now;
            notu.Sabitlendi = false;
            DegisiklikOldu();
        }

        /// <summary>Çöp kutusundaki notu geri getirir.</summary>
        public void GeriYukle(Not notu)
        {
            DepodaOlmali(notu);
            notu.Silindi = false;
            notu.SilinmeTarihi = null;
            DegisiklikOldu();
        }

        /// <summary>Notu kalıcı olarak listeden siler.</summary>
        public bool Sil(Not notu)
        {
            bool silindi = _notlar.Remove(notu);
            if (silindi) DegisiklikOldu();
            return silindi;
        }

        /// <summary>Çöp kutusundaki tüm notları kalıcı olarak siler. Silinen sayıyı döndürür.</summary>
        public int CopuBosalt()
        {
            int silinen = _notlar.RemoveAll(n => n.Silindi);
            if (silinen > 0) DegisiklikOldu();
            return silinen;
        }

        /// <summary>
        /// Görünüme (notlar / çöp), arama metnine ve kategoriye uyan notlar.
        /// Notlar görünümünde sabitlenenler en üstte, ardından seçilen sıralama uygulanır.
        /// Çöp kutusunda en son silinen en üsttedir.
        /// </summary>
        public List<Not> Filtrele(string aranan, string? kategori,
                                  NotGorunumu gorunum = NotGorunumu.Notlar,
                                  NotSiralama siralama = NotSiralama.SonDuzenlenen)
        {
            IEnumerable<Not> sonuc = _notlar
                .Where(n => n.Silindi == (gorunum == NotGorunumu.CopKutusu))
                .Where(n => n.Iceriyor(aranan))
                .Where(n => kategori == null || string.Equals(n.Kategori, kategori, StringComparison.CurrentCultureIgnoreCase));

            if (gorunum == NotGorunumu.CopKutusu)
            {
                return sonuc.OrderByDescending(n => n.SilinmeTarihi ?? n.DuzenlemeTarihi).ToList();
            }

            IOrderedEnumerable<Not> sirali = sonuc.OrderByDescending(n => n.Sabitlendi);
            sirali = siralama switch
            {
                NotSiralama.EnYeni => sirali.ThenByDescending(n => n.OlusturmaTarihi),
                NotSiralama.EnEski => sirali.ThenBy(n => n.OlusturmaTarihi),
                NotSiralama.BasligaGore => sirali.ThenBy(n => n.Baslik, StringComparer.CurrentCultureIgnoreCase),
                _ => sirali.ThenByDescending(n => n.DuzenlemeTarihi)
            };
            return sirali.ToList();
        }

        /// <summary>Kullanılan kategorilerin alfabetik listesi (tekrarsız, çöptekiler hariç).</summary>
        public List<string> Kategoriler()
        {
            return _notlar
                .Where(n => !n.Silindi)
                .Select(n => n.Kategori)
                .Where(k => k.Length > 0)
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .OrderBy(k => k, StringComparer.CurrentCulture)
                .ToList();
        }

        /// <summary>Tüm notları verilen listeyle değiştirir (dosyadan yükleme sonrası).</summary>
        public void TumunuDegistir(IEnumerable<Not> notlar)
        {
            _notlar.Clear();
            _notlar.AddRange(notlar);
            KaydedilmemisDegisiklikVar = false;
            Degisti?.Invoke();
        }

        /// <summary>Dışarıdan gelen notları ekler; aynı Id'ye sahip olanları atlar. Eklenen sayıyı döndürür.</summary>
        public int IceAktar(IEnumerable<Not> notlar)
        {
            var mevcutIdler = new HashSet<Guid>(_notlar.Select(n => n.Id));
            int eklenen = 0;

            foreach (Not notu in notlar)
            {
                if (mevcutIdler.Add(notu.Id))
                {
                    _notlar.Add(notu);
                    eklenen++;
                }
            }

            if (eklenen > 0) DegisiklikOldu();
            return eklenen;
        }

        public void KaydedildiOlarakIsaretle() => KaydedilmemisDegisiklikVar = false;

        private void DepodaOlmali(Not notu)
        {
            if (!_notlar.Contains(notu))
            {
                throw new InvalidOperationException("İşlem yapılmak istenen not bulunamadı.");
            }
        }

        private void DegisiklikOldu()
        {
            KaydedilmemisDegisiklikVar = true;
            Degisti?.Invoke();
        }
    }
}
