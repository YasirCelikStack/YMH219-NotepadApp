namespace NotepadApp
{
    /// <summary>
    /// Notları bellekte List&lt;Not&gt; koleksiyonunda yönetir: ekle, güncelle, sil, ara, filtrele.
    /// Dosya işleriyle ilgilenmez; bu iş NotKaydedici sınıflarındadır.
    /// </summary>
    public class NotDeposu
    {
        private readonly List<Not> _notlar = new();

        public IReadOnlyList<Not> Notlar => _notlar;
        public int Sayi => _notlar.Count;

        /// <summary>Son dosya kaydından sonra değişiklik oldu mu?</summary>
        public bool KaydedilmemisDegisiklikVar { get; private set; }

        /// <summary>Koleksiyon değişti (ekleme, güncelleme, silme, yükleme).</summary>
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
            if (!_notlar.Contains(notu))
            {
                throw new InvalidOperationException("Güncellenmek istenen not bulunamadı.");
            }

            notu.Guncelle(baslik, icerik, icerikRtf, kategori);
            DegisiklikOldu();
        }

        public bool Sil(Not notu)
        {
            bool silindi = _notlar.Remove(notu);
            if (silindi) DegisiklikOldu();
            return silindi;
        }

        /// <summary>Arama metnine ve kategoriye uyan notlar, en son düzenlenen en üstte.</summary>
        public List<Not> Filtrele(string aranan, string? kategori)
        {
            return _notlar
                .Where(n => n.Iceriyor(aranan))
                .Where(n => kategori == null || string.Equals(n.Kategori, kategori, StringComparison.CurrentCultureIgnoreCase))
                .OrderByDescending(n => n.DuzenlemeTarihi)
                .ToList();
        }

        /// <summary>Kullanılan kategorilerin alfabetik listesi (tekrarsız).</summary>
        public List<string> Kategoriler()
        {
            return _notlar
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

        private void DegisiklikOldu()
        {
            KaydedilmemisDegisiklikVar = true;
            Degisti?.Invoke();
        }
    }
}
