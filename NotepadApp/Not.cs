namespace NotepadApp
{
    /// <summary>
    /// Tek bir not: başlık, içerik, kategori, renk, sabitleme ve tarih bilgileri.
    /// Serileştirme (JSON/XML) için parametresiz yapıcı ve public get/set özellikleri gereklidir.
    /// </summary>
    public class Not
    {
        public const int BaslikMaksUzunluk = 100;

        public Guid Id { get; set; } = Guid.NewGuid();
        public string Baslik { get; set; } = "";

        /// <summary>Düz metin içerik: arama, önizleme ve .txt dışa aktarma için kullanılır.</summary>
        public string Icerik { get; set; } = "";

        /// <summary>Biçimli içerik (kalın, renk, madde işareti vb.) RTF olarak. Boşsa düz metin kullanılır.</summary>
        public string IcerikRtf { get; set; } = "";

        public string Kategori { get; set; } = "";
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
        public DateTime DuzenlemeTarihi { get; set; } = DateTime.Now;

        /// <summary>Sabitlenen not listede her zaman en üstte durur.</summary>
        public bool Sabitlendi { get; set; }

        /// <summary>Listede notun solunda görünen renk etiketi.</summary>
        public NotRengi Renk { get; set; } = NotRengi.Yok;

        /// <summary>true ise not çöp kutusundadır (geri yüklenebilir).</summary>
        public bool Silindi { get; set; }

        /// <summary>Çöp kutusuna taşındığı zaman (çöpte değilse null).</summary>
        public DateTime? SilinmeTarihi { get; set; }

        /// <summary>Serileştirici (JsonSerializer / XmlSerializer) nesneyi oluştururken bunu kullanır.</summary>
        public Not() { }

        public Not(string baslik, string icerik, string icerikRtf, string kategori)
        {
            BilgileriAyarla(baslik, icerik, icerikRtf, kategori);
            OlusturmaTarihi = DateTime.Now;
            DuzenlemeTarihi = OlusturmaTarihi;
        }

        /// <summary>Notun bilgilerini değiştirir ve düzenleme tarihini günceller.</summary>
        public void Guncelle(string baslik, string icerik, string icerikRtf, string kategori)
        {
            BilgileriAyarla(baslik, icerik, icerikRtf, kategori);
            DuzenlemeTarihi = DateTime.Now;
        }

        /// <summary>Başlıkta, içerikte veya kategoride aranan metin geçiyor mu? (büyük/küçük harf duyarsız)</summary>
        public bool Iceriyor(string aranan)
        {
            if (string.IsNullOrWhiteSpace(aranan)) return true;

            const StringComparison karsilastirma = StringComparison.CurrentCultureIgnoreCase;
            return Baslik.Contains(aranan, karsilastirma)
                || Icerik.Contains(aranan, karsilastirma)
                || Kategori.Contains(aranan, karsilastirma);
        }

        /// <summary>Listede gösterilecek kısa önizleme: içeriğin ilk satırları, tek satır hâlinde.</summary>
        public string Onizleme(int maksUzunluk = 120)
        {
            var satirlar = Icerik
                .Split('\n')
                .Select(s => s.Trim())
                .Where(s => s.Length > 0);

            string metin = string.Join("  ", satirlar);
            if (metin.Length == 0) return "Boş not";
            return metin.Length <= maksUzunluk ? metin : metin[..maksUzunluk].TrimEnd() + "…";
        }

        /// <summary>İçerikteki kelime sayısı (boşluklara göre).</summary>
        public static int KelimeSay(string metin)
        {
            return metin.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        }

        /// <summary>Listede gösterilecek metin (ekran okuyucular ve hata ayıklama için).</summary>
        public override string ToString()
        {
            string kategori = Kategori.Length > 0 ? $"[{Kategori}] " : "";
            return $"{(Sabitlendi ? "📌 " : "")}{kategori}{Baslik}   — {DuzenlemeTarihi:dd.MM.yyyy HH:mm}";
        }

        private void BilgileriAyarla(string baslik, string icerik, string icerikRtf, string kategori)
        {
            baslik = baslik.Trim();
            if (baslik.Length == 0)
            {
                throw new ArgumentException("Not başlığı boş olamaz.");
            }
            if (baslik.Length > BaslikMaksUzunluk)
            {
                throw new ArgumentException($"Not başlığı en fazla {BaslikMaksUzunluk} karakter olabilir.");
            }

            Baslik = baslik;
            Icerik = icerik;
            IcerikRtf = icerikRtf;
            Kategori = kategori.Trim();
        }
    }
}
