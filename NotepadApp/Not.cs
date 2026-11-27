namespace NotepadApp
{
    /// <summary>
    /// Tek bir not: başlık, içerik, kategori ve tarih bilgileri.
    /// Serileştirme (JSON/XML) için parametresiz yapıcı ve public get/set özellikleri gereklidir.
    /// </summary>
    public class Not
    {
        public const int BaslikMaksUzunluk = 100;

        public Guid Id { get; set; } = Guid.NewGuid();
        public string Baslik { get; set; } = "";

        /// <summary>Düz metin içerik: arama ve .txt dışa aktarma için kullanılır.</summary>
        public string Icerik { get; set; } = "";

        /// <summary>Biçimli içerik (kalın, italik vb.) RTF olarak. Boşsa düz metin kullanılır.</summary>
        public string IcerikRtf { get; set; } = "";

        public string Kategori { get; set; } = "";
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
        public DateTime DuzenlemeTarihi { get; set; } = DateTime.Now;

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

        /// <summary>Listede görünecek metin.</summary>
        public override string ToString()
        {
            string kategori = Kategori.Length > 0 ? $"[{Kategori}] " : "";
            return $"{kategori}{Baslik}   — {DuzenlemeTarihi:dd.MM.yyyy HH:mm}";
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
