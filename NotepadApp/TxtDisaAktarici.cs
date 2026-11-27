namespace NotepadApp
{
    /// <summary>Bir notu düz metin (.txt) dosyası olarak dışa aktarır.</summary>
    public static class TxtDisaAktarici
    {
        public static void DisaAktar(Not notu, string yol)
        {
            using var yazici = new StreamWriter(yol, append: false, System.Text.Encoding.UTF8);

            yazici.WriteLine(notu.Baslik);
            yazici.WriteLine(new string('=', Math.Min(notu.Baslik.Length, 60)));
            if (notu.Kategori.Length > 0) yazici.WriteLine($"Kategori       : {notu.Kategori}");
            yazici.WriteLine($"Oluşturulma    : {notu.OlusturmaTarihi:dd.MM.yyyy HH:mm}");
            yazici.WriteLine($"Son düzenleme  : {notu.DuzenlemeTarihi:dd.MM.yyyy HH:mm}");
            yazici.WriteLine();
            yazici.WriteLine(notu.Icerik);
        }

        /// <summary>Not başlığından geçerli bir dosya adı üretir (\ / : * ? " &lt; &gt; | karakterleri atılır).</summary>
        public static string DosyaAdiOner(Not notu)
        {
            char[] gecersiz = Path.GetInvalidFileNameChars();
            string ad = new string(notu.Baslik.Where(c => !gecersiz.Contains(c)).ToArray()).Trim();
            return (ad.Length == 0 ? "not" : ad) + ".txt";
        }
    }
}
