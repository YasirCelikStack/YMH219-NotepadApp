namespace NotepadApp
{
    /// <summary>Dosyaya yazılan kök nesne: sürüm bilgisi, kayıt tarihi ve not listesi.</summary>
    public class NotDosyasi
    {
        public int Surum { get; set; } = 2; // 2: renk, sabitleme ve çöp kutusu alanları eklendi
        public DateTime KayitTarihi { get; set; } = DateTime.Now;
        public List<Not> Notlar { get; set; } = new();
    }

    /// <summary>Not dosyası okunabildi ama içeriği bozuk (geçersiz JSON/XML) olduğunda fırlatılır.</summary>
    public class NotDosyasiBozukException : Exception
    {
        public NotDosyasiBozukException(string mesaj, Exception? ic = null) : base(mesaj, ic) { }
    }

    /// <summary>
    /// Notları bir dosyaya serileştirip kaydeden / dosyadan yükleyen sınıfların ortak atası.
    /// Alt sınıflar biçimi belirler (JSON, XML). Form hangisini kullandığını bilmeden çağırır (polymorphism).
    /// </summary>
    public abstract class NotKaydedici
    {
        /// <summary>Dosya uzantısı, ör. ".json"</summary>
        public abstract string Uzanti { get; }

        /// <summary>Kaydet/Aç penceresindeki filtre metni.</summary>
        public abstract string DosyaFiltresi { get; }

        /// <summary>Notları dosyaya yazar. Klasör yoksa oluşturur.</summary>
        public void Kaydet(string yol, IEnumerable<Not> notlar)
        {
            string? klasor = Path.GetDirectoryName(yol);
            if (!string.IsNullOrEmpty(klasor)) Directory.CreateDirectory(klasor);

            var dosya = new NotDosyasi { KayitTarihi = DateTime.Now, Notlar = notlar.ToList() };

            // Önce geçici dosyaya yaz, sonra asıl dosyanın yerine koy:
            // yazma yarıda kesilirse (elektrik gitti vb.) eski dosya bozulmaz.
            string geciciYol = yol + ".tmp";
            using (var yazici = new StreamWriter(geciciYol, append: false, new System.Text.UTF8Encoding(false)))
            {
                Yaz(yazici, dosya);
            }
            File.Move(geciciYol, yol, overwrite: true);
        }

        /// <summary>
        /// Dosyadan notları okur.
        /// Dosya yoksa FileNotFoundException, içerik bozuksa NotDosyasiBozukException fırlatır.
        /// </summary>
        public List<Not> Yukle(string yol)
        {
            if (!File.Exists(yol))
            {
                throw new FileNotFoundException("Not dosyası bulunamadı.", yol);
            }

            NotDosyasi? dosya;
            using (var okuyucu = new StreamReader(yol, System.Text.Encoding.UTF8))
            {
                dosya = Oku(okuyucu);
            }

            if (dosya?.Notlar == null)
            {
                throw new NotDosyasiBozukException("Dosyada not listesi bulunamadı.");
            }

            return Dogrula(dosya.Notlar);
        }

        /// <summary>Alt sınıf: nesneyi kendi biçiminde yazar.</summary>
        protected abstract void Yaz(StreamWriter yazici, NotDosyasi dosya);

        /// <summary>Alt sınıf: kendi biçimindeki metni nesneye çevirir. Bozuksa NotDosyasiBozukException fırlatır.</summary>
        protected abstract NotDosyasi? Oku(StreamReader okuyucu);

        /// <summary>
        /// Dosyadan gelen veriyi temizler: boş kayıtları atar, eksik alanları doldurur,
        /// tekrarlanan Id'leri yeniler. Elle düzenlenmiş dosyalarda uygulamanın çökmesini önler.
        /// </summary>
        private static List<Not> Dogrula(List<Not> notlar)
        {
            var temiz = new List<Not>();
            var idler = new HashSet<Guid>();

            foreach (Not? notu in notlar)
            {
                if (notu == null) continue;

                notu.Baslik = string.IsNullOrWhiteSpace(notu.Baslik) ? "(başlıksız)" : notu.Baslik;
                notu.Icerik ??= "";
                notu.IcerikRtf ??= "";
                notu.Kategori ??= "";
                if (!Enum.IsDefined(notu.Renk)) notu.Renk = NotRengi.Yok;     // elle bozulmuş renk değeri
                if (!notu.Silindi) notu.SilinmeTarihi = null;
                else notu.SilinmeTarihi ??= notu.DuzenlemeTarihi;

                if (notu.Id == Guid.Empty || !idler.Add(notu.Id))
                {
                    notu.Id = Guid.NewGuid();
                    idler.Add(notu.Id);
                }

                temiz.Add(notu);
            }

            return temiz;
        }

        /// <summary>Dosya uzantısına göre uygun kaydediciyi seçer (.xml → XML, diğerleri → JSON).</summary>
        public static NotKaydedici UzantiyaGore(string yol)
        {
            return Path.GetExtension(yol).Equals(".xml", StringComparison.OrdinalIgnoreCase)
                ? new XmlNotKaydedici()
                : new JsonNotKaydedici();
        }
    }
}
