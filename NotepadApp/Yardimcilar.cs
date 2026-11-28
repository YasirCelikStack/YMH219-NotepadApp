using System.Text;

namespace NotepadApp
{
    /// <summary>Tarihleri "5 dk önce", "dün 14:20" gibi okunur biçime çevirir.</summary>
    public static class TarihYardimcisi
    {
        public static string Goreli(DateTime tarih) => Goreli(tarih, DateTime.Now);

        /// <param name="simdi">Test edilebilirlik için "şimdi" dışarıdan verilebilir.</param>
        public static string Goreli(DateTime tarih, DateTime simdi)
        {
            TimeSpan fark = simdi - tarih;

            if (fark.TotalSeconds < 0) return tarih.ToString("dd.MM.yyyy HH:mm"); // gelecekteki tarih (saat yanlışsa)
            if (fark.TotalMinutes < 1) return "az önce";
            if (fark.TotalMinutes < 60) return $"{(int)fark.TotalMinutes} dk önce";
            if (tarih.Date == simdi.Date) return $"bugün {tarih:HH:mm}";
            if (tarih.Date == simdi.Date.AddDays(-1)) return $"dün {tarih:HH:mm}";
            if (fark.TotalDays < 7) return $"{(int)Math.Ceiling(fark.TotalDays)} gün önce";
            if (tarih.Year == simdi.Year) return tarih.ToString("d MMM");
            return tarih.ToString("dd.MM.yyyy");
        }
    }

    /// <summary>
    /// RTF içindeki yazı rengini temaya uyarlar.
    /// Açık temada yazılan not koyu temada açılınca siyah yazı koyu zeminde görünmez (veya tersi).
    /// Bu sınıf RTF renk tablosundaki tema yazı renklerini o anki temanın yazı rengiyle değiştirir;
    /// kullanıcının bilerek seçtiği renkler (kırmızı, mavi...) korunur.
    /// </summary>
    public static class RtfRenkDuzeltici
    {
        public static string TemayaUyarla(string rtf, Tema hedef)
        {
            if (string.IsNullOrEmpty(rtf)) return rtf;

            string yeni = RtfRengi(hedef.Metin);
            var sonuc = new StringBuilder(rtf);
            foreach (Color renk in Tema.TumMetinRenkleri)
            {
                string eski = RtfRengi(renk);
                if (eski != yeni) sonuc.Replace(eski + ";", yeni + ";");
            }
            return sonuc.ToString();
        }

        /// <summary>RTF renk tablosundaki biçim: \red30\green33\blue40</summary>
        private static string RtfRengi(Color c) => $"\\red{c.R}\\green{c.G}\\blue{c.B}";
    }
}
