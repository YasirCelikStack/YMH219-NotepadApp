namespace NotepadApp
{
    /// <summary>
    /// Uygulamanın renk paleti. Açık ve koyu olmak üzere iki hazır tema vardır.
    /// Tüm kontroller renklerini buradan alır; yeni bir tema eklemek için yeni bir nesne oluşturmak yeterlidir.
    /// </summary>
    public sealed record Tema(
        string Ad,
        bool Koyu,
        Color Arka,          // pencere arka planı
        Color SolPanel,      // not listesinin arka planı
        Color Kart,          // not kartı
        Color KartUstunde,   // fare üstündeyken kart
        Color KartSecili,    // seçili kart
        Color Metin,         // ana yazı rengi
        Color SoluMetin,     // ikincil (gri) yazı rengi
        Color Vurgu,         // vurgu rengi (seçim, ana butonlar)
        Color VurguMetin,    // vurgu rengi üzerindeki yazı
        Color Kenarlik,      // ince çizgiler, çerçeveler
        Color Girdi,         // metin kutuları
        Color Editor,        // not yazma alanı
        Color Menu)          // menü ve araç çubukları
    {
        public static readonly Tema Acik = new(
            "Açık", false,
            Arka: Color.FromArgb(243, 244, 248),
            SolPanel: Color.FromArgb(234, 236, 242),
            Kart: Color.White,
            KartUstunde: Color.FromArgb(249, 250, 253),
            KartSecili: Color.FromArgb(228, 236, 255),
            Metin: Color.FromArgb(30, 33, 40),
            SoluMetin: Color.FromArgb(108, 114, 128),
            Vurgu: Color.FromArgb(79, 110, 247),
            VurguMetin: Color.White,
            Kenarlik: Color.FromArgb(216, 220, 230),
            Girdi: Color.White,
            Editor: Color.White,
            Menu: Color.FromArgb(250, 250, 252));

        public static readonly Tema KoyuTema = new(
            "Koyu", true,
            Arka: Color.FromArgb(24, 25, 30),
            SolPanel: Color.FromArgb(30, 32, 38),
            Kart: Color.FromArgb(40, 42, 50),
            KartUstunde: Color.FromArgb(47, 49, 58),
            KartSecili: Color.FromArgb(46, 56, 90),
            Metin: Color.FromArgb(232, 234, 240),
            SoluMetin: Color.FromArgb(150, 156, 170),
            Vurgu: Color.FromArgb(110, 140, 255),
            VurguMetin: Color.White,
            Kenarlik: Color.FromArgb(58, 61, 72),
            Girdi: Color.FromArgb(37, 39, 46),
            Editor: Color.FromArgb(33, 35, 41),
            Menu: Color.FromArgb(30, 32, 38));

        /// <summary>Her iki temanın yazı rengi: RTF içinde tema değişince yer değiştirilecek renkler.</summary>
        public static IEnumerable<Color> TumMetinRenkleri => new[] { Acik.Metin, KoyuTema.Metin, Color.Black };
    }

    /// <summary>
    /// Menü, araç çubuğu ve durum çubuğu (ToolStrip) renklerini temaya göre veren tablo.
    /// ToolStripProfessionalRenderer bu tablodaki renkleri kullanarak çizer.
    /// </summary>
    public sealed class TemaRenkTablosu : ProfessionalColorTable
    {
        private readonly Tema _tema;

        public TemaRenkTablosu(Tema tema)
        {
            _tema = tema;
            UseSystemColors = false;
        }

        private Color Secili => Color.FromArgb(_tema.Koyu ? 70 : 40, _tema.Vurgu);

        public override Color ToolStripGradientBegin => _tema.Menu;
        public override Color ToolStripGradientMiddle => _tema.Menu;
        public override Color ToolStripGradientEnd => _tema.Menu;
        public override Color ToolStripBorder => _tema.Menu;
        public override Color ToolStripDropDownBackground => _tema.Menu;
        public override Color MenuStripGradientBegin => _tema.Menu;
        public override Color MenuStripGradientEnd => _tema.Menu;
        public override Color StatusStripGradientBegin => _tema.Menu;
        public override Color StatusStripGradientEnd => _tema.Menu;
        public override Color MenuBorder => _tema.Kenarlik;
        public override Color MenuItemBorder => _tema.Vurgu;
        public override Color MenuItemSelected => Secili;
        public override Color MenuItemSelectedGradientBegin => Secili;
        public override Color MenuItemSelectedGradientEnd => Secili;
        public override Color MenuItemPressedGradientBegin => _tema.Menu;
        public override Color MenuItemPressedGradientEnd => _tema.Menu;
        public override Color ImageMarginGradientBegin => _tema.Menu;
        public override Color ImageMarginGradientMiddle => _tema.Menu;
        public override Color ImageMarginGradientEnd => _tema.Menu;
        public override Color ButtonSelectedHighlight => Secili;
        public override Color ButtonSelectedGradientBegin => Secili;
        public override Color ButtonSelectedGradientMiddle => Secili;
        public override Color ButtonSelectedGradientEnd => Secili;
        public override Color ButtonSelectedBorder => _tema.Vurgu;
        public override Color ButtonPressedGradientBegin => Secili;
        public override Color ButtonPressedGradientMiddle => Secili;
        public override Color ButtonPressedGradientEnd => Secili;
        public override Color ButtonCheckedGradientBegin => Secili;
        public override Color ButtonCheckedGradientMiddle => Secili;
        public override Color ButtonCheckedGradientEnd => Secili;
        public override Color CheckBackground => Secili;
        public override Color CheckSelectedBackground => Secili;
        public override Color CheckPressedBackground => Secili;
        public override Color SeparatorDark => _tema.Kenarlik;
        public override Color SeparatorLight => _tema.Menu;
        public override Color GripDark => _tema.Kenarlik;
        public override Color GripLight => _tema.Menu;
    }
}
