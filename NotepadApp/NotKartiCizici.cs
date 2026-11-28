using System.Drawing.Drawing2D;

namespace NotepadApp
{
    /// <summary>
    /// Not listesindeki tek bir kartı çizer: renk şeridi, başlık, sabitleme simgesi, önizleme,
    /// kategori etiketi ve göreli tarih. Liste kontrolünden ayrı tutulduğu için tek başına da test edilebilir.
    /// </summary>
    public sealed class NotKartiCizici : IDisposable
    {
        private readonly Font _baslikFont;
        private readonly Font _metinFont;
        private readonly Font _kucukFont;
        private readonly StringFormat _tekSatir = new(StringFormatFlags.NoWrap)
        {
            Trimming = StringTrimming.EllipsisCharacter,
            LineAlignment = StringAlignment.Center
        };
        private readonly StringFormat _sagaYasli = new(StringFormatFlags.NoWrap)
        {
            Alignment = StringAlignment.Far,
            LineAlignment = StringAlignment.Center
        };

        public NotKartiCizici(FontFamily aile)
        {
            _baslikFont = new Font(aile, 10.5f, FontStyle.Bold);
            _metinFont = new Font(aile, 9f, FontStyle.Regular);
            _kucukFont = new Font(aile, 8f, FontStyle.Regular);
        }

        /// <summary>Kartın 96 DPI'daki yüksekliği (piksel).</summary>
        public const int TemelYukseklik = 84;

        /// <param name="alan">Liste öğesinin dikdörtgeni (kart bunun biraz içine çizilir).</param>
        public void Ciz(Graphics g, Rectangle alan, Not notu, bool secili, bool fareUstunde, Tema tema, float olcek = 1f)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Arka plan (kartlar arası boşluk liste rengiyle dolar)
            using (var arka = new SolidBrush(tema.SolPanel))
            {
                g.FillRectangle(arka, alan);
            }

            float bosluk = 5 * olcek;
            var kart = new RectangleF(alan.X + bosluk, alan.Y + bosluk * 0.6f, alan.Width - bosluk * 2, alan.Height - bosluk * 1.2f);
            float yaricap = 9 * olcek;

            using GraphicsPath yol = YuvarlakDikdortgen(kart, yaricap);

            // Hafif gölge
            using (var golgeYol = YuvarlakDikdortgen(new RectangleF(kart.X, kart.Y + 1.5f * olcek, kart.Width, kart.Height), yaricap))
            using (var golge = new SolidBrush(Color.FromArgb(tema.Koyu ? 60 : 18, 0, 0, 0)))
            {
                g.FillPath(golge, golgeYol);
            }

            Color kartRengi = secili ? tema.KartSecili : fareUstunde ? tema.KartUstunde : tema.Kart;
            using (var dolgu = new SolidBrush(kartRengi))
            {
                g.FillPath(dolgu, yol);
            }

            // Sol kenarda notun renk şeridi
            Color notRengi = NotRenkleri.RenkOf(notu.Renk);
            if (notu.Renk != NotRengi.Yok)
            {
                GraphicsState durum = g.Save();
                g.SetClip(yol);
                using (var serit = new SolidBrush(notRengi))
                {
                    g.FillRectangle(serit, kart.X, kart.Y, 5 * olcek, kart.Height);
                }
                g.Restore(durum);
            }

            using (var cerceve = new Pen(secili ? tema.Vurgu : tema.Kenarlik, secili ? 1.8f * olcek : 1f))
            {
                g.DrawPath(cerceve, yol);
            }

            float sol = kart.X + 14 * olcek;
            float sag = kart.Right - 10 * olcek;
            float genislik = sag - sol;

            // 1. satır: (sabitleme simgesi) + başlık
            float baslikX = sol;
            if (notu.Sabitlendi)
            {
                RaptiyeCiz(g, sol + 5 * olcek, kart.Y + 18 * olcek, olcek, tema.Vurgu);
                baslikX += 15 * olcek;
            }

            using (var metin = new SolidBrush(tema.Metin))
            {
                g.DrawString(notu.Baslik, _baslikFont, metin,
                    new RectangleF(baslikX, kart.Y + 7 * olcek, sag - baslikX, 22 * olcek), _tekSatir);
            }

            // 2. satır: içerik önizlemesi
            using (var soluk = new SolidBrush(tema.SoluMetin))
            {
                g.DrawString(notu.Onizleme(), _metinFont, soluk,
                    new RectangleF(sol, kart.Y + 29 * olcek, genislik, 20 * olcek), _tekSatir);

                // 3. satır sağ: göreli tarih (çöpte silinme tarihi)
                string tarih = notu.Silindi && notu.SilinmeTarihi != null
                    ? "silindi: " + TarihYardimcisi.Goreli(notu.SilinmeTarihi.Value)
                    : TarihYardimcisi.Goreli(notu.DuzenlemeTarihi);
                g.DrawString(tarih, _kucukFont, soluk,
                    new RectangleF(sol, kart.Y + 52 * olcek, genislik, 20 * olcek), _sagaYasli);
            }

            // 3. satır sol: kategori etiketi (çip)
            if (notu.Kategori.Length > 0)
            {
                Color cipRengi = notu.Renk != NotRengi.Yok ? notRengi : tema.Vurgu;
                SizeF boyut = g.MeasureString(notu.Kategori, _kucukFont);
                float cipGenislik = Math.Min(boyut.Width + 12 * olcek, genislik * 0.6f);
                var cip = new RectangleF(sol, kart.Y + 53 * olcek, cipGenislik, 18 * olcek);

                using GraphicsPath cipYol = YuvarlakDikdortgen(cip, 9 * olcek);
                using (var cipDolgu = new SolidBrush(Color.FromArgb(tema.Koyu ? 70 : 38, cipRengi)))
                {
                    g.FillPath(cipDolgu, cipYol);
                }
                using (var cipYazi = new SolidBrush(tema.Koyu ? Color.FromArgb(235, 238, 245) : Koyulastir(cipRengi)))
                {
                    var yaziAlani = RectangleF.Inflate(cip, -5 * olcek, 0);
                    g.DrawString(notu.Kategori, _kucukFont, cipYazi, yaziAlani, _tekSatir);
                }
            }
        }

        /// <summary>Küçük bir raptiye: yuvarlak baş ve iğne.</summary>
        private static void RaptiyeCiz(Graphics g, float x, float y, float olcek, Color renk)
        {
            using var firca = new SolidBrush(renk);
            using var kalem = new Pen(renk, 1.6f * olcek);
            g.DrawLine(kalem, x, y, x - 3 * olcek, y + 6 * olcek);
            g.FillEllipse(firca, x - 4 * olcek, y - 7 * olcek, 8 * olcek, 8 * olcek);
        }

        private static Color Koyulastir(Color c) =>
            Color.FromArgb((int)(c.R * 0.55), (int)(c.G * 0.55), (int)(c.B * 0.55));

        public static GraphicsPath YuvarlakDikdortgen(RectangleF r, float yaricap)
        {
            float d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
            var yol = new GraphicsPath();
            if (d <= 0)
            {
                yol.AddRectangle(r);
                return yol;
            }
            yol.AddArc(r.X, r.Y, d, d, 180, 90);
            yol.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            yol.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            yol.CloseFigure();
            return yol;
        }

        public void Dispose()
        {
            _baslikFont.Dispose();
            _metinFont.Dispose();
            _kucukFont.Dispose();
            _tekSatir.Dispose();
            _sagaYasli.Dispose();
        }
    }
}
