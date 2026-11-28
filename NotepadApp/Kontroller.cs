using System.Drawing.Drawing2D;

namespace NotepadApp
{
    /// <summary>
    /// Notları kart olarak gösteren liste. ListBox'tan türer; çizimi kendisi yapar (OwnerDraw)
    /// ve fare üstündeki kartı vurgular. Kartın nasıl çizileceğini NotKartiCizici bilir.
    /// </summary>
    public class NotListesi : ListBox
    {
        private readonly NotKartiCizici _cizici;
        private int _fareUstundekiIndeks = -1;

        public Tema Tema { get; set; } = Tema.Acik;

        /// <summary>Liste boşken ortada gösterilecek yazı.</summary>
        public string BosMetni { get; set; } = "Henüz not yok";

        public NotListesi()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            IntegralHeight = false;
            BorderStyle = BorderStyle.None;
            _cizici = new NotKartiCizici(new FontFamily("Segoe UI"));
            SetStyle(ControlStyles.ResizeRedraw, true);
        }

        /// <summary>Ekran ölçeği: %100 → 1, %150 → 1,5. Kart yüksekliği ve çizimler buna göre büyür.</summary>
        private float Olcek { get; set; } = 1f;

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            using (Graphics g = CreateGraphics())
            {
                Olcek = g.DpiY / 96f;
            }
            ItemHeight = (int)(NotKartiCizici.TemelYukseklik * Olcek);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            if (Items[e.Index] is not Not notu) return;

            bool secili = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            _cizici.Ciz(e.Graphics, e.Bounds, notu, secili, e.Index == _fareUstundekiIndeks, Tema, Olcek);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            // WM_PAINT (0x000F) sonrası: liste boşsa ortaya bilgi yazısı çiz
            if (m.Msg == 0x000F && Items.Count == 0)
            {
                using Graphics g = CreateGraphics();
                using var firca = new SolidBrush(Tema.SoluMetin);
                using var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(BosMetni, Font, firca, ClientRectangle, bicim);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int indeks = IndexFromPoint(e.Location);
            if (indeks != _fareUstundekiIndeks) FareUstunuDegistir(indeks);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            FareUstunuDegistir(-1);
        }

        /// <summary>Sağ tıkta önce tıklanan notu seç (bağlam menüsü o not için açılsın).</summary>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                int indeks = IndexFromPoint(e.Location);
                if (indeks >= 0) SelectedIndex = indeks;
            }
            base.OnMouseDown(e);
        }

        private void FareUstunuDegistir(int yeni)
        {
            int eski = _fareUstundekiIndeks;
            _fareUstundekiIndeks = yeni;
            if (eski >= 0 && eski < Items.Count) Invalidate(GetItemRectangle(eski));
            if (yeni >= 0 && yeni < Items.Count) Invalidate(GetItemRectangle(yeni));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _cizici.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Renk seçmek için yuvarlak buton. Seçiliyken etrafında halka çizilir.
    /// "Renksiz" seçenek çapraz çizgili daire olarak gösterilir.
    /// </summary>
    public class RenkDugmesi : Control
    {
        private bool _secili;
        private bool _fareUstunde;

        public NotRengi Renk { get; }
        public Tema Tema { get; set; } = Tema.Acik;

        public bool Secili
        {
            get => _secili;
            set
            {
                _secili = value;
                Invalidate();
            }
        }

        public RenkDugmesi(NotRengi renk)
        {
            Renk = renk;
            Size = new Size(24, 24);
            Margin = new Padding(2, 3, 2, 0);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _fareUstunde = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _fareUstunde = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? Tema.Arka);

            float kenar = Math.Min(Width, Height);
            var daire = new RectangleF(4, 4, kenar - 8, kenar - 8);
            if (_fareUstunde && !_secili) daire.Inflate(1, 1);

            if (Renk == NotRengi.Yok)
            {
                using var kalem = new Pen(Tema.SoluMetin, 1.5f);
                g.DrawEllipse(kalem, daire);
                g.DrawLine(kalem, daire.Left + 3, daire.Bottom - 3, daire.Right - 3, daire.Top + 3);
            }
            else
            {
                using var firca = new SolidBrush(NotRenkleri.RenkOf(Renk));
                g.FillEllipse(firca, daire);
            }

            if (_secili)
            {
                using var halka = new Pen(Tema.Metin, 2f);
                g.DrawEllipse(halka, 1.5f, 1.5f, kenar - 3, kenar - 3);
            }
        }
    }
}
