namespace NotepadApp
{
    /// <summary>Notu listede ayırt etmek için seçilebilen renk etiketi.</summary>
    public enum NotRengi
    {
        Yok,
        Kirmizi,
        Turuncu,
        Sari,
        Yesil,
        Mavi,
        Mor
    }

    /// <summary>Hangi notlar listelensin: normal notlar mı, çöp kutusundakiler mi?</summary>
    public enum NotGorunumu
    {
        Notlar,
        CopKutusu
    }

    /// <summary>Not listesinin sıralama biçimi. (Sabitlenen notlar her zaman en üsttedir.)</summary>
    public enum NotSiralama
    {
        SonDuzenlenen,
        EnYeni,
        EnEski,
        BasligaGore
    }

    /// <summary>Renk ve sıralama değerlerinin ekranda görünen adları ve gerçek renkleri.</summary>
    public static class NotRenkleri
    {
        public static readonly NotRengi[] Tumu =
        {
            NotRengi.Yok, NotRengi.Kirmizi, NotRengi.Turuncu, NotRengi.Sari, NotRengi.Yesil, NotRengi.Mavi, NotRengi.Mor
        };

        public static Color RenkOf(NotRengi renk) => renk switch
        {
            NotRengi.Kirmizi => Color.FromArgb(239, 83, 80),
            NotRengi.Turuncu => Color.FromArgb(255, 152, 0),
            NotRengi.Sari => Color.FromArgb(253, 200, 48),
            NotRengi.Yesil => Color.FromArgb(102, 187, 106),
            NotRengi.Mavi => Color.FromArgb(66, 165, 245),
            NotRengi.Mor => Color.FromArgb(171, 71, 188),
            _ => Color.Empty
        };

        public static string AdOf(NotRengi renk) => renk switch
        {
            NotRengi.Kirmizi => "Kırmızı",
            NotRengi.Turuncu => "Turuncu",
            NotRengi.Sari => "Sarı",
            NotRengi.Yesil => "Yeşil",
            NotRengi.Mavi => "Mavi",
            NotRengi.Mor => "Mor",
            _ => "Renksiz"
        };

        public static string AdOf(NotSiralama siralama) => siralama switch
        {
            NotSiralama.EnYeni => "En yeni oluşturulan",
            NotSiralama.EnEski => "En eski oluşturulan",
            NotSiralama.BasligaGore => "Başlığa göre (A-Z)",
            _ => "Son düzenlenen"
        };
    }
}
