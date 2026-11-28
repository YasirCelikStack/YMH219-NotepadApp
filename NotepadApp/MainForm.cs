using System.Diagnostics;
using System.Runtime.InteropServices;

namespace NotepadApp
{
    /// <summary>
    /// Ana pencere: solda kart görünümlü not listesi (arama, kategori, sıralama, Notlar / Çöp Kutusu),
    /// sağda düzenleyici (başlık, sabitleme, kategori, renk, biçim çubuğu).
    /// Notlar AppData klasöründeki notlar.json dosyasında saklanır ve açılışta otomatik yüklenir.
    /// Ayarlar (tema, sıralama, otomatik kaydetme) aynı klasördeki ayarlar.json dosyasındadır.
    /// </summary>
    public class MainForm : Form
    {
        private const string TumKategoriler = "Tüm kategoriler";

        private static readonly float[] YaziBoyutlari = { 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 36 };

        private static readonly (string Ad, Color Renk)[] YaziRenkleri =
        {
            ("Kırmızı", Color.FromArgb(229, 57, 53)),
            ("Turuncu", Color.FromArgb(245, 124, 0)),
            ("Yeşil", Color.FromArgb(56, 142, 60)),
            ("Mavi", Color.FromArgb(30, 136, 229)),
            ("Mor", Color.FromArgb(142, 36, 170))
        };

        private static readonly (string Ad, Color Renk)[] VurguRenkleri =
        {
            ("Sarı", Color.FromArgb(255, 238, 88)),
            ("Yeşil", Color.FromArgb(165, 230, 140)),
            ("Mavi", Color.FromArgb(144, 202, 249)),
            ("Pembe", Color.FromArgb(248, 187, 208))
        };

        // ---------- Veri, ayarlar ve dosya ----------
        private readonly NotDeposu _depo = new();
        private readonly NotKaydedici _kaydedici = new JsonNotKaydedici();
        private readonly string _veriYolu;
        private readonly AyarDeposu _ayarDeposu;
        private readonly Ayarlar _ayarlar;

        // ---------- Durum ----------
        private Not? _seciliNot;            // düzenleyicide açık olan not (null = yeni not)
        private NotGorunumu _gorunum = NotGorunumu.Notlar;
        private bool _editorDegisti;        // düzenleyicide kaydedilmemiş değişiklik var mı
        private bool _ekranDolduruluyor;    // programın kendisi alanları doldururken "değişti" sayma
        private bool _listeGuncelleniyor;   // liste yenilenirken seçim olayını yok say
        private NotRengi _yeniNotRengi = NotRengi.Yok; // henüz kaydedilmemiş yeni notun rengi
        private bool _yeniNotSabit;                     // henüz kaydedilmemiş yeni not sabitlenecek mi

        // ---------- Menü ----------
        private readonly MenuStrip _menu = new();
        private readonly ToolStripMenuItem _mnuOtomatikKaydet = new("Otomatik kaydet") { CheckOnClick = true };
        private readonly ToolStripMenuItem _mnuKoyuTema = new("Koyu tema") { CheckOnClick = true, ShortcutKeys = Keys.Control | Keys.T };
        private readonly ToolStripMenuItem _mnuSiralama = new("Sıralama");

        // ---------- Sol panel: liste ----------
        private readonly Label _lblSolBaslik = new() { Text = "📒 Notlarım", Dock = DockStyle.Top, Height = 38, Font = new Font("Segoe UI", 15, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
        private readonly TextBox _txtAra = new() { Dock = DockStyle.Top, PlaceholderText = "🔍  Ara (başlık, içerik, kategori)", Font = new Font("Segoe UI", 10.5f), BorderStyle = BorderStyle.FixedSingle };
        private readonly ComboBox _cmbKategoriFiltre = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _cmbSiralama = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly RadioButton _rdoNotlar = GorunumDugmesi("Notlar");
        private readonly RadioButton _rdoCop = GorunumDugmesi("Çöp Kutusu");
        private readonly NotListesi _lstNotlar = new() { Dock = DockStyle.Fill };
        private readonly Button _btnYeni = new() { Text = "＋  Yeni Not", Dock = DockStyle.Bottom, Height = 40, Tag = "vurgu", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };
        private readonly Button _btnCopuBosalt = new() { Text = "Çöp Kutusunu Boşalt", Dock = DockStyle.Bottom, Height = 40, Tag = "tehlike", Visible = false };
        private readonly ContextMenuStrip _baglamMenusu = new();

        // ---------- Sağ panel: düzenleyici ----------
        private readonly Label _lblCopBilgi = new() { Dock = DockStyle.Top, Height = 34, Tag = "uyari", TextAlign = ContentAlignment.MiddleLeft, Visible = false, Padding = new Padding(10, 0, 0, 0), Text = "🗑  Bu not çöp kutusunda. Düzenlemek için önce geri yükleyin." };
        private readonly TextBox _txtBaslik = new() { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 17, FontStyle.Bold), MaxLength = Not.BaslikMaksUzunluk, PlaceholderText = "Başlık", BorderStyle = BorderStyle.None };
        private readonly CheckBox _chkSabitle = new() { Text = "📌 Sabitle", Appearance = Appearance.Button, AutoSize = false, Size = new Size(124, 32), TextAlign = ContentAlignment.MiddleCenter, Anchor = AnchorStyles.Right };
        private readonly ComboBox _cmbKategori = new() { Width = 190, DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 10), Anchor = AnchorStyles.Left };
        private readonly FlowLayoutPanel _renkPaneli = new() { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Left, Margin = new Padding(0) };
        private readonly ToolStrip _bicimCubugu = new() { GripStyle = ToolStripGripStyle.Hidden, Dock = DockStyle.Top, Padding = new Padding(4, 2, 4, 2) };
        private readonly ToolStripComboBox _cmbYaziBoyutu = new() { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Width = 56, ToolTipText = "Yazı boyutu" };
        private readonly Panel _editorCercevesi = new() { Dock = DockStyle.Fill, Padding = new Padding(14, 12, 8, 8), Tag = "editor" };
        private readonly RichTextBox _rtbIcerik = new() { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 11.5f), AcceptsTab = true, BorderStyle = BorderStyle.None, BulletIndent = 14 };
        private readonly Label _lblTarihler = new() { Dock = DockStyle.Fill, Tag = "soluk", TextAlign = ContentAlignment.MiddleLeft };
        private readonly Label _lblSayac = new() { Dock = DockStyle.Fill, Tag = "soluk", TextAlign = ContentAlignment.MiddleRight };
        private readonly Button _btnKaydet = new() { Text = "💾  Kaydet", Width = 120, Height = 36, Tag = "vurgu" };
        private readonly Button _btnSil = new() { Text = "🗑  Çöpe Taşı", Width = 120, Height = 36 };
        private readonly Button _btnTxt = new() { Text = "📄  .txt Dışa Aktar", Width = 150, Height = 36 };
        private readonly Button _btnGeriYukle = new() { Text = "↩  Geri Yükle", Width = 130, Height = 36, Tag = "vurgu", Visible = false };
        private readonly Button _btnKaliciSil = new() { Text = "Kalıcı Olarak Sil", Width = 150, Height = 36, Tag = "tehlike", Visible = false };

        // ---------- Durum çubuğu ----------
        private readonly StatusStrip _durumCubugu = new() { SizingGrip = false };
        private readonly ToolStripStatusLabel _lblDurum = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        private readonly ToolStripStatusLabel _lblSayi = new();
        private readonly ToolStripStatusLabel _lblSonKayit = new();

        private SplitContainer? _bolucu;

        public MainForm()
        {
            string klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YMH219-NotepadApp");
            _veriYolu = Path.Combine(klasor, "notlar.json");
            _ayarDeposu = new AyarDeposu(Path.Combine(klasor, "ayarlar.json"));
            _ayarlar = _ayarDeposu.Yukle();

            Text = "Not Defteri - YMH219";
            Font = new Font("Segoe UI", 9.75f);
            Size = new Size(1120, 700);
            MinimumSize = new Size(860, 520);
            StartPosition = FormStartPosition.CenterScreen;

            MenuyuOlustur();
            ArayuzuOlustur();
            OlaylariBagla();

            _mnuOtomatikKaydet.Checked = _ayarlar.OtomatikKaydet;
            _mnuKoyuTema.Checked = _ayarlar.KoyuTema;
            TemaUygula();

            Load += (s, e) => NotlariDosyadanYukle(ilkAcilis: true);
            FormClosing += MainForm_FormClosing;
        }

        // =====================================================================
        // Arayüz kurulumu
        // =====================================================================

        private void MenuyuOlustur()
        {
            var dosya = new ToolStripMenuItem("&Dosya");
            dosya.DropDownItems.Add(MenuOgesi("Yeni Not", Keys.Control | Keys.N, (s, e) => YeniNot()));
            dosya.DropDownItems.Add(MenuOgesi("Notu Kaydet", Keys.Control | Keys.S, (s, e) => NotuKaydet()));
            dosya.DropDownItems.Add(MenuOgesi("Notu Çöp Kutusuna Taşı", Keys.None, (s, e) => NotuCopeTasi()));
            dosya.DropDownItems.Add(new ToolStripSeparator());
            dosya.DropDownItems.Add(MenuOgesi("Tüm Notları Dosyaya Kaydet", Keys.Control | Keys.Shift | Keys.S, (s, e) => DosyayaKaydet(sessiz: false)));
            dosya.DropDownItems.Add(MenuOgesi("Notları Dosyadan Yeniden Yükle", Keys.F5, (s, e) => YenidenYukle()));
            dosya.DropDownItems.Add(new ToolStripSeparator());
            dosya.DropDownItems.Add(MenuOgesi("Notu .txt Olarak Dışa Aktar...", Keys.Control | Keys.E, (s, e) => TxtDisaAktar()));
            dosya.DropDownItems.Add(MenuOgesi("Tüm Notları Dışa Aktar (JSON / XML)...", Keys.None, (s, e) => TumunuDisaAktar()));
            dosya.DropDownItems.Add(MenuOgesi("Notları İçe Aktar (JSON / XML)...", Keys.None, (s, e) => IceAktar()));
            dosya.DropDownItems.Add(new ToolStripSeparator());
            dosya.DropDownItems.Add(MenuOgesi("Çöp Kutusunu Boşalt", Keys.None, (s, e) => CopuBosalt()));
            dosya.DropDownItems.Add(MenuOgesi("Veri Klasörünü Aç", Keys.None, (s, e) => VeriKlasorunuAc()));
            dosya.DropDownItems.Add(MenuOgesi("Çıkış", Keys.Alt | Keys.F4, (s, e) => Close()));

            var duzen = new ToolStripMenuItem("Dü&zen");
            duzen.DropDownItems.Add(MenuOgesi("Kalın", Keys.Control | Keys.B, (s, e) => BicimDegistir(FontStyle.Bold)));
            duzen.DropDownItems.Add(MenuOgesi("İtalik", Keys.Control | Keys.I, (s, e) => BicimDegistir(FontStyle.Italic)));
            duzen.DropDownItems.Add(MenuOgesi("Altı Çizili", Keys.Control | Keys.U, (s, e) => BicimDegistir(FontStyle.Underline)));
            duzen.DropDownItems.Add(MenuOgesi("Üstü Çizili", Keys.None, (s, e) => BicimDegistir(FontStyle.Strikeout)));
            duzen.DropDownItems.Add(MenuOgesi("Madde İşaretli Liste", Keys.Control | Keys.L, (s, e) => MaddeIsaretiDegistir()));
            duzen.DropDownItems.Add(MenuOgesi("Biçimi Temizle", Keys.None, (s, e) => BicimiTemizle()));
            duzen.DropDownItems.Add(new ToolStripSeparator());
            duzen.DropDownItems.Add(MenuOgesi("Notu Sabitle / Kaldır", Keys.Control | Keys.P, (s, e) => _chkSabitle.Checked = !_chkSabitle.Checked));
            duzen.DropDownItems.Add(MenuOgesi("Ara", Keys.Control | Keys.F, (s, e) => _txtAra.Focus()));

            var gorunum = new ToolStripMenuItem("&Görünüm");
            gorunum.DropDownItems.Add(MenuOgesi("Notlar", Keys.Control | Keys.D1, (s, e) => _rdoNotlar.Checked = true));
            gorunum.DropDownItems.Add(MenuOgesi("Çöp Kutusu", Keys.Control | Keys.D2, (s, e) => _rdoCop.Checked = true));
            gorunum.DropDownItems.Add(new ToolStripSeparator());
            foreach (NotSiralama siralama in Enum.GetValues<NotSiralama>())
            {
                var oge = new ToolStripMenuItem(NotRenkleri.AdOf(siralama)) { Tag = siralama };
                oge.Click += (s, e) => _cmbSiralama.SelectedIndex = (int)siralama;
                _mnuSiralama.DropDownItems.Add(oge);
            }
            gorunum.DropDownItems.Add(_mnuSiralama);
            gorunum.DropDownItems.Add(new ToolStripSeparator());
            gorunum.DropDownItems.Add(_mnuKoyuTema);

            var ayarlar = new ToolStripMenuItem("&Ayarlar");
            ayarlar.DropDownItems.Add(_mnuOtomatikKaydet);

            var yardim = new ToolStripMenuItem("&Yardım");
            yardim.DropDownItems.Add(MenuOgesi("Kısayollar", Keys.F1, (s, e) => Kisayollar()));
            yardim.DropDownItems.Add(MenuOgesi("Hakkında", Keys.None, (s, e) => Hakkinda()));

            _menu.Items.AddRange(new ToolStripItem[] { dosya, duzen, gorunum, ayarlar, yardim });
            MainMenuStrip = _menu;
        }

        private static ToolStripMenuItem MenuOgesi(string metin, Keys kisayol, EventHandler tiklama)
        {
            var oge = new ToolStripMenuItem(metin, null, tiklama);
            if (kisayol != Keys.None) oge.ShortcutKeys = kisayol;
            return oge;
        }

        private static RadioButton GorunumDugmesi(string metin) => new()
        {
            Text = metin,
            Appearance = Appearance.Button,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(0, 0, 4, 0),
            FlatStyle = FlatStyle.Flat
        };

        private void ArayuzuOlustur()
        {
            // ---------------- Sol panel ----------------
            var filtreSatiri = new TableLayoutPanel { Dock = DockStyle.Top, Height = 34, ColumnCount = 2, Padding = new Padding(0, 6, 0, 0) };
            filtreSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            filtreSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            _cmbKategoriFiltre.Margin = new Padding(0, 0, 3, 0);
            _cmbSiralama.Margin = new Padding(3, 0, 0, 0);
            filtreSatiri.Controls.Add(_cmbKategoriFiltre, 0, 0);
            filtreSatiri.Controls.Add(_cmbSiralama, 1, 0);

            foreach (NotSiralama siralama in Enum.GetValues<NotSiralama>())
            {
                _cmbSiralama.Items.Add(NotRenkleri.AdOf(siralama));
            }

            var gorunumSatiri = new TableLayoutPanel { Dock = DockStyle.Top, Height = 40, ColumnCount = 2, Padding = new Padding(0, 6, 0, 2) };
            gorunumSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            gorunumSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            gorunumSatiri.Controls.Add(_rdoNotlar, 0, 0);
            gorunumSatiri.Controls.Add(_rdoCop, 1, 0);
            _rdoNotlar.Checked = true;

            var solPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 6, 10, 10), Tag = "sol" };
            solPanel.Controls.Add(_lstNotlar);                                        // Fill önce
            solPanel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 6, Tag = "sol" });
            solPanel.Controls.Add(gorunumSatiri);
            solPanel.Controls.Add(filtreSatiri);
            solPanel.Controls.Add(_txtAra);
            solPanel.Controls.Add(_lblSolBaslik);
            solPanel.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 8, Tag = "sol" });
            solPanel.Controls.Add(_btnYeni);
            solPanel.Controls.Add(_btnCopuBosalt);
            filtreSatiri.Tag = "sol";
            gorunumSatiri.Tag = "sol";

            // ---------------- Sağ panel ----------------
            // 1. satır: başlık + sabitle
            var baslikSatiri = new TableLayoutPanel { Dock = DockStyle.Top, Height = 48, ColumnCount = 2, Padding = new Padding(2, 6, 0, 4) };
            baslikSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            baslikSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            baslikSatiri.Controls.Add(_txtBaslik, 0, 0);
            baslikSatiri.Controls.Add(_chkSabitle, 1, 0);

            // 2. satır: kategori + renk
            foreach (NotRengi renk in NotRenkleri.Tumu)
            {
                var dugme = new RenkDugmesi(renk);
                dugme.Click += (s, e) => RenkSec(renk);
                new ToolTip().SetToolTip(dugme, NotRenkleri.AdOf(renk));
                _renkPaneli.Controls.Add(dugme);
            }

            var ozellikSatiri = new TableLayoutPanel { Dock = DockStyle.Top, Height = 40, ColumnCount = 5, Padding = new Padding(0, 4, 0, 4) };
            ozellikSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ozellikSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ozellikSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 24));
            ozellikSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ozellikSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ozellikSatiri.Controls.Add(Etiket("Kategori"), 0, 0);
            ozellikSatiri.Controls.Add(_cmbKategori, 1, 0);
            ozellikSatiri.Controls.Add(Etiket("Renk"), 3, 0);
            ozellikSatiri.Controls.Add(_renkPaneli, 4, 0);

            BicimCubugunuOlustur();

            _editorCercevesi.Controls.Add(_rtbIcerik);
            _editorCercevesi.Paint += (s, e) =>
            {
                using var kalem = new Pen(_ayarlar.Tema.Kenarlik);
                e.Graphics.DrawRectangle(kalem, 0, 0, _editorCercevesi.Width - 1, _editorCercevesi.Height - 1);
            };

            // Alt kısım: tarih + sayaç satırı ve butonlar
            var bilgiSatiri = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 28, ColumnCount = 2 };
            bilgiSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            bilgiSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            bilgiSatiri.Controls.Add(_lblTarihler, 0, 0);
            bilgiSatiri.Controls.Add(_lblSayac, 1, 0);

            var altButonlar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(0, 6, 0, 0) };
            altButonlar.Controls.AddRange(new Control[] { _btnKaydet, _btnGeriYukle, _btnSil, _btnKaliciSil, _btnTxt });

            var sagPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 8, 16, 8) };
            sagPanel.Controls.Add(_editorCercevesi);   // Fill önce
            sagPanel.Controls.Add(_bicimCubugu);
            sagPanel.Controls.Add(ozellikSatiri);
            sagPanel.Controls.Add(baslikSatiri);
            sagPanel.Controls.Add(_lblCopBilgi);
            sagPanel.Controls.Add(bilgiSatiri);
            sagPanel.Controls.Add(altButonlar);

            // ---------------- Bölücü (sol | sağ) ----------------
            _bolucu = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1, SplitterWidth = 1 };
            _bolucu.Panel1.Controls.Add(solPanel);
            _bolucu.Panel2.Controls.Add(sagPanel);

            // ---------------- Durum çubuğu ----------------
            _durumCubugu.Items.AddRange(new ToolStripItem[] { _lblDurum, _lblSayi, new ToolStripSeparator(), _lblSonKayit });

            Controls.Add(_bolucu);
            Controls.Add(_durumCubugu);
            Controls.Add(_menu);

            _lstNotlar.ContextMenuStrip = _baglamMenusu;

            // Bölücü konumu ancak form boyutu belli olunca ayarlanabilir
            Shown += (s, e) =>
            {
                if (_bolucu != null) _bolucu.SplitterDistance = (int)(350 * DpiOlcegi());
            };
        }

        private void BicimCubugunuOlustur()
        {
            _bicimCubugu.Items.Add(BicimDugmesi("K", "Kalın (Ctrl+B)", FontStyle.Bold));
            _bicimCubugu.Items.Add(BicimDugmesi("İ", "İtalik (Ctrl+I)", FontStyle.Italic));
            _bicimCubugu.Items.Add(BicimDugmesi("A", "Altı çizili (Ctrl+U)", FontStyle.Underline));
            _bicimCubugu.Items.Add(BicimDugmesi("S", "Üstü çizili", FontStyle.Strikeout));
            _bicimCubugu.Items.Add(new ToolStripSeparator());

            foreach (float boyut in YaziBoyutlari) _cmbYaziBoyutu.Items.Add(boyut.ToString());
            _cmbYaziBoyutu.SelectedIndexChanged += (s, e) =>
            {
                if (!_ekranDolduruluyor && float.TryParse(_cmbYaziBoyutu.SelectedItem as string, out float boyut)) YaziBoyutuAyarla(boyut);
            };
            _bicimCubugu.Items.Add(new ToolStripLabel("Boyut"));
            _bicimCubugu.Items.Add(_cmbYaziBoyutu);
            _bicimCubugu.Items.Add(new ToolStripSeparator());

            var yaziRengi = new ToolStripDropDownButton("Yazı rengi") { ToolTipText = "Seçili yazının rengi" };
            yaziRengi.DropDownItems.Add(new ToolStripMenuItem("Otomatik", RenkKaresi(Color.Gray), (s, e) => YaziRengiAyarla(null)));
            foreach (var (ad, renk) in YaziRenkleri)
            {
                yaziRengi.DropDownItems.Add(new ToolStripMenuItem(ad, RenkKaresi(renk), (s, e) => YaziRengiAyarla(renk)));
            }

            var vurgu = new ToolStripDropDownButton("Vurgula") { ToolTipText = "Fosforlu kalem" };
            vurgu.DropDownItems.Add(new ToolStripMenuItem("Vurguyu kaldır", null, (s, e) => VurguAyarla(null)));
            foreach (var (ad, renk) in VurguRenkleri)
            {
                vurgu.DropDownItems.Add(new ToolStripMenuItem(ad, RenkKaresi(renk), (s, e) => VurguAyarla(renk)));
            }

            _bicimCubugu.Items.Add(yaziRengi);
            _bicimCubugu.Items.Add(vurgu);
            _bicimCubugu.Items.Add(new ToolStripSeparator());
            _bicimCubugu.Items.Add(new ToolStripButton("• Liste", null, (s, e) => MaddeIsaretiDegistir()) { ToolTipText = "Madde işaretli liste (Ctrl+L)" });
            _bicimCubugu.Items.Add(new ToolStripButton("Sola", null, (s, e) => HizalamaAyarla(HorizontalAlignment.Left)) { ToolTipText = "Sola hizala" });
            _bicimCubugu.Items.Add(new ToolStripButton("Ortala", null, (s, e) => HizalamaAyarla(HorizontalAlignment.Center)) { ToolTipText = "Ortala" });
            _bicimCubugu.Items.Add(new ToolStripButton("Sağa", null, (s, e) => HizalamaAyarla(HorizontalAlignment.Right)) { ToolTipText = "Sağa hizala" });
            _bicimCubugu.Items.Add(new ToolStripSeparator());
            _bicimCubugu.Items.Add(new ToolStripButton("Biçimi temizle", null, (s, e) => BicimiTemizle()));
        }

        private static Label Etiket(string metin) =>
            new() { Text = metin, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 8, 0), Tag = "soluk" };

        private ToolStripButton BicimDugmesi(string metin, string ipucu, FontStyle stil)
        {
            return new ToolStripButton(metin, null, (s, e) => BicimDegistir(stil))
            {
                ToolTipText = ipucu,
                Font = new Font("Segoe UI", 10, stil | FontStyle.Bold),
                AutoSize = false,
                Width = 30
            };
        }

        private static readonly Dictionary<Color, Bitmap> RenkKareleri = new();

        /// <summary>Menüde renk seçeneklerinin yanında görünen küçük renkli kare (her renk için bir kez oluşturulur).</summary>
        private static Bitmap RenkKaresi(Color renk)
        {
            if (RenkKareleri.TryGetValue(renk, out Bitmap? hazir)) return hazir;

            var resim = new Bitmap(14, 14);
            RenkKareleri[renk] = resim;
            using Graphics g = Graphics.FromImage(resim);
            using var firca = new SolidBrush(renk);
            g.FillRectangle(firca, 1, 1, 12, 12);
            g.DrawRectangle(Pens.Gray, 1, 1, 11, 11);
            return resim;
        }

        private void OlaylariBagla()
        {
            _btnYeni.Click += (s, e) => YeniNot();
            _btnKaydet.Click += (s, e) => NotuKaydet();
            _btnSil.Click += (s, e) => NotuCopeTasi();
            _btnTxt.Click += (s, e) => TxtDisaAktar();
            _btnGeriYukle.Click += (s, e) => NotuGeriYukle();
            _btnKaliciSil.Click += (s, e) => NotuKaliciSil();
            _btnCopuBosalt.Click += (s, e) => CopuBosalt();

            _txtAra.TextChanged += (s, e) => ListeyiYenile();
            _cmbKategoriFiltre.SelectedIndexChanged += (s, e) => ListeyiYenile();
            _cmbSiralama.SelectedIndexChanged += CmbSiralama_SelectedIndexChanged;
            _rdoNotlar.CheckedChanged += (s, e) => { if (_rdoNotlar.Checked) GorunumuDegistir(NotGorunumu.Notlar); };
            _rdoCop.CheckedChanged += (s, e) => { if (_rdoCop.Checked) GorunumuDegistir(NotGorunumu.CopKutusu); };

            _lstNotlar.SelectedIndexChanged += LstNotlar_SelectedIndexChanged;
            _lstNotlar.KeyDown += LstNotlar_KeyDown;
            _baglamMenusu.Opening += BaglamMenusu_Opening;

            // Düzenleyicide bir şey değişince "kaydedilmedi" işareti
            _txtBaslik.TextChanged += (s, e) => EditorDegisti();
            _cmbKategori.TextChanged += (s, e) => EditorDegisti();
            _rtbIcerik.TextChanged += (s, e) =>
            {
                EditorDegisti();
                SayaciGuncelle();
            };
            _rtbIcerik.SelectionChanged += (s, e) => YaziBoyutunuGoster();
            _chkSabitle.CheckedChanged += (s, e) => SabitlemeDegisti();

            _mnuKoyuTema.CheckedChanged += (s, e) =>
            {
                _ayarlar.KoyuTema = _mnuKoyuTema.Checked;
                _ayarDeposu.Kaydet(_ayarlar);
                TemaUygula();
            };
            _mnuOtomatikKaydet.CheckedChanged += (s, e) =>
            {
                _ayarlar.OtomatikKaydet = _mnuOtomatikKaydet.Checked;
                _ayarDeposu.Kaydet(_ayarlar);
            };

            _depo.Degisti += () =>
            {
                KategorileriYenile();
                SayiyiGuncelle();
            };
        }

        // =====================================================================
        // Tema
        // =====================================================================

        /// <summary>Seçili temanın renklerini tüm kontrollere uygular.</summary>
        private void TemaUygula()
        {
            Tema t = _ayarlar.Tema;

            // Editördeki biçimli içeriği koru: renk ayarı tüm yazıyı boyayabileceği için önce RTF'yi al
            string? rtf = _rtbIcerik.IsHandleCreated ? _rtbIcerik.Rtf : null;
            bool degisti = _editorDegisti;

            SuspendLayout();
            BackColor = t.Arka;
            ForeColor = t.Metin;

            var cizici = new ToolStripProfessionalRenderer(new TemaRenkTablosu(t)) { RoundedEdges = false };
            foreach (ToolStrip cubuk in new ToolStrip[] { _menu, _bicimCubugu, _durumCubugu, _baglamMenusu })
            {
                cubuk.Renderer = cizici;
                cubuk.BackColor = t.Menu;
                cubuk.ForeColor = t.Metin;
                OgeRenkleriniAyarla(cubuk.Items, t);
            }

            KontrolRenkleriniAyarla(this, t);

            _lstNotlar.Tema = t;
            _lstNotlar.BackColor = t.SolPanel;
            _lstNotlar.Invalidate();

            foreach (RenkDugmesi dugme in _renkPaneli.Controls.OfType<RenkDugmesi>())
            {
                dugme.Tema = t;
                dugme.Invalidate();
            }

            if (rtf != null)
            {
                _ekranDolduruluyor = true;
                _rtbIcerik.Rtf = RtfRenkDuzeltici.TemayaUyarla(rtf, t);
                _ekranDolduruluyor = false;
                EditorDurumunuAyarla(degisti);
            }

            ResumeLayout();
            BaslikCubuguTemasi(t.Koyu);
            Invalidate(true);
        }

        private void OgeRenkleriniAyarla(ToolStripItemCollection ogeler, Tema t)
        {
            foreach (ToolStripItem oge in ogeler)
            {
                oge.ForeColor = t.Metin;

                if (oge is ToolStripDropDownItem acilir)
                {
                    acilir.DropDown.BackColor = t.Menu;
                    OgeRenkleriniAyarla(acilir.DropDownItems, t);
                }

                if (oge is ToolStripComboBox kutu)
                {
                    kutu.BackColor = t.Girdi;
                    kutu.ForeColor = t.Metin;
                    kutu.FlatStyle = FlatStyle.Flat;
                }
            }
        }

        private void KontrolRenkleriniAyarla(Control ana, Tema t)
        {
            foreach (Control c in ana.Controls)
            {
                string? etiket = c.Tag as string;

                switch (c)
                {
                    case ToolStrip:
                    case NotListesi:
                    case RenkDugmesi:
                        continue; // bunların renkleri ayrıca ayarlanıyor

                    case SplitContainer bolucu:
                        bolucu.BackColor = t.Kenarlik; // ince ayırıcı çizgi
                        bolucu.Panel1.BackColor = t.SolPanel;
                        bolucu.Panel2.BackColor = t.Arka;
                        KontrolRenkleriniAyarla(bolucu.Panel1, t);
                        KontrolRenkleriniAyarla(bolucu.Panel2, t);
                        continue;

                    case RichTextBox rtb:
                        rtb.BackColor = t.Editor;
                        rtb.ForeColor = t.Metin;
                        continue;

                    case TextBox kutu:
                        kutu.BackColor = kutu == _txtBaslik ? t.Arka : t.Girdi;
                        kutu.ForeColor = t.Metin;
                        continue;

                    case ComboBox kombo:
                        kombo.FlatStyle = FlatStyle.Flat;
                        kombo.BackColor = t.Girdi;
                        kombo.ForeColor = t.Metin;
                        continue;

                    case ButtonBase dugme:
                        DugmeStiliAyarla(dugme, t);
                        continue;

                    case Label yazi:
                        if (etiket == "uyari")
                        {
                            yazi.BackColor = Karistir(Color.FromArgb(255, 167, 38), t.Arka, t.Koyu ? 0.25f : 0.2f);
                            yazi.ForeColor = t.Metin;
                        }
                        else
                        {
                            yazi.BackColor = Color.Transparent;
                            yazi.ForeColor = etiket == "soluk" ? t.SoluMetin : t.Metin;
                        }
                        continue;
                }

                // Paneller ve diğer kapsayıcılar
                c.BackColor = etiket switch
                {
                    "sol" => t.SolPanel,
                    "editor" => t.Editor,
                    _ => ana is SplitterPanel sp && sp.Parent is SplitContainer sc && sp == sc.Panel1 ? t.SolPanel : InheritedBack(ana, t)
                };
                c.ForeColor = t.Metin;
                KontrolRenkleriniAyarla(c, t);
            }
        }

        /// <summary>Etiketsiz kapsayıcı, içinde bulunduğu panelin rengini alır.</summary>
        private static Color InheritedBack(Control ana, Tema t) => ana is Form ? t.Arka : ana.BackColor;

        private static void DugmeStiliAyarla(ButtonBase dugme, Tema t)
        {
            string? etiket = dugme.Tag as string;
            dugme.FlatStyle = FlatStyle.Flat;
            dugme.Cursor = Cursors.Hand;

            Color arka = etiket switch
            {
                "vurgu" => t.Vurgu,
                "tehlike" => Color.FromArgb(229, 57, 53),
                _ => t.Kart
            };

            dugme.BackColor = arka;
            dugme.ForeColor = etiket is "vurgu" or "tehlike" ? Color.White : t.Metin;
            dugme.FlatAppearance.BorderColor = etiket is "vurgu" or "tehlike" ? arka : t.Kenarlik;
            dugme.FlatAppearance.MouseOverBackColor = Karistir(Color.White, arka, t.Koyu ? 0.08f : 0.12f);
            dugme.FlatAppearance.MouseDownBackColor = Karistir(Color.Black, arka, 0.12f);

            // Görünüm seçici (Notlar / Çöp) ve Sabitle: işaretliyken vurgu renginde görünsün
            dugme.FlatAppearance.CheckedBackColor = Karistir(t.Vurgu, t.Kart, t.Koyu ? 0.45f : 0.22f);
        }

        /// <summary>İki rengi karıştırır: oran 1 → tamamen a, 0 → tamamen b.</summary>
        private static Color Karistir(Color a, Color b, float oran)
        {
            return Color.FromArgb(
                (int)(a.R * oran + b.R * (1 - oran)),
                (int)(a.G * oran + b.G * (1 - oran)),
                (int)(a.B * oran + b.B * (1 - oran)));
        }

        // Windows 10/11'de pencerenin başlık çubuğunu da koyu yapar
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        private void BaslikCubuguTemasi(bool koyu)
        {
            if (!IsHandleCreated) return;
            try
            {
                int deger = koyu ? 1 : 0;
                DwmSetWindowAttribute(Handle, 20, ref deger, sizeof(int)); // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                // eski Windows: başlık çubuğu açık kalır
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            BaslikCubuguTemasi(_ayarlar.KoyuTema);
        }

        private float DpiOlcegi()
        {
            using Graphics g = CreateGraphics();
            return g.DpiX / 96f;
        }

        // =====================================================================
        // Dosya işlemleri (yükle / kaydet)
        // =====================================================================

        /// <summary>notlar.json dosyasını okuyup notları belleğe alır. Dosya yoksa veya bozuksa kullanıcıyı bilgilendirir.</summary>
        private void NotlariDosyadanYukle(bool ilkAcilis)
        {
            try
            {
                List<Not> notlar = _kaydedici.Yukle(_veriYolu);
                _depo.TumunuDegistir(notlar);
                Durum($"{notlar.Count} not yüklendi.");
                _lblSonKayit.Text = $"Dosya: {File.GetLastWriteTime(_veriYolu):dd.MM.yyyy HH:mm}";
            }
            catch (FileNotFoundException)
            {
                // İlk açılışta dosyanın olmaması normaldir
                _depo.TumunuDegistir(Array.Empty<Not>());
                Durum(ilkAcilis
                    ? "Kayıtlı not dosyası bulunamadı; yeni bir not defteri başlatıldı."
                    : "Not dosyası bulunamadı.");
                _lblSonKayit.Text = "Henüz kaydedilmedi";

                if (!ilkAcilis)
                {
                    MessageBox.Show($"Not dosyası bulunamadı:\n{_veriYolu}", "Dosya bulunamadı",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (NotDosyasiBozukException ex)
            {
                // Bozuk dosyanın üzerine yazmadan önce yedeğini al
                string? yedek = BozukDosyayiYedekle();
                _depo.TumunuDegistir(Array.Empty<Not>());
                MessageBox.Show(
                    $"Not dosyası okunamadı, içeriği bozuk.\n{ex.Message}\n\n" +
                    (yedek != null ? $"Bozuk dosya yedeklendi:\n{yedek}\n\n" : "") +
                    "Boş bir not defteriyle devam ediliyor.",
                    "Bozuk dosya", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Durum("Bozuk not dosyası yedeklendi, boş defterle başlandı.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _depo.TumunuDegistir(Array.Empty<Not>());
                MessageBox.Show($"Not dosyası okunamadı:\n{ex.Message}", "Okuma hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                Durum("Not dosyası okunamadı.");
            }

            _cmbSiralama.SelectedIndex = (int)_ayarlar.Siralama;
            EditoruTemizle();
            ListeyiYenile();
        }

        /// <summary>Tüm notları notlar.json dosyasına yazar. Başarılıysa true döner.</summary>
        private bool DosyayaKaydet(bool sessiz)
        {
            try
            {
                _kaydedici.Kaydet(_veriYolu, _depo.Notlar);
                _depo.KaydedildiOlarakIsaretle();
                _lblSonKayit.Text = $"Son kayıt: {DateTime.Now:HH:mm:ss}";
                if (!sessiz) Durum($"{_depo.Sayi} not dosyaya kaydedildi.");
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show($"Notlar dosyaya kaydedilemedi:\n{ex.Message}", "Kayıt hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                Durum("Kayıt başarısız!");
                return false;
            }
        }

        /// <summary>Otomatik kaydetme açıksa her işlemden sonra dosyaya yazar.</summary>
        private void OtomatikKaydet()
        {
            if (_ayarlar.OtomatikKaydet) DosyayaKaydet(sessiz: true);
        }

        private string? BozukDosyayiYedekle()
        {
            try
            {
                string yedek = Path.Combine(Path.GetDirectoryName(_veriYolu)!,
                    $"notlar.bozuk_{DateTime.Now:yyyyMMdd_HHmmss}.json");
                File.Copy(_veriYolu, yedek, overwrite: true);
                return yedek;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        private void YenidenYukle()
        {
            if (!DegisikliklerIcinOnayAl()) return;

            if (_depo.KaydedilmemisDegisiklikVar &&
                MessageBox.Show("Dosyaya kaydedilmemiş değişiklikler kaybolacak. Devam edilsin mi?", "Yeniden yükle",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            NotlariDosyadanYukle(ilkAcilis: false);
        }

        // =====================================================================
        // Not işlemleri (yeni / kaydet / sabitle / renk / çöp)
        // =====================================================================

        private void YeniNot()
        {
            if (!DegisikliklerIcinOnayAl()) return;

            // Çöp kutusundayken yeni not: önce Notlar görünümüne dön
            if (_gorunum == NotGorunumu.CopKutusu)
            {
                _rdoNotlar.Checked = true;
                if (_gorunum == NotGorunumu.CopKutusu) return; // kullanıcı vazgeçti
            }

            EditoruTemizle();
            _lstNotlar.ClearSelected();
            _txtBaslik.Focus();
            Durum("Yeni not: başlık ve içerik yazıp Kaydet'e basın.");
        }

        /// <summary>Düzenleyicideki notu kaydeder (yeniyse ekler, varsa günceller). Başarılıysa true döner.</summary>
        private bool NotuKaydet()
        {
            if (_gorunum == NotGorunumu.CopKutusu) return false;

            string baslik = _txtBaslik.Text.Trim();
            if (baslik.Length == 0)
            {
                MessageBox.Show("Lütfen nota bir başlık verin.", "Başlık gerekli", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _txtBaslik.Focus();
                return false;
            }

            string icerik = _rtbIcerik.Text;
            string rtf = _rtbIcerik.Rtf ?? "";
            string kategori = _cmbKategori.Text.Trim();

            try
            {
                if (_seciliNot == null)
                {
                    Not yeni = _depo.Ekle(baslik, icerik, rtf, kategori);
                    _depo.RenkAyarla(yeni, _yeniNotRengi);
                    _depo.SabitlemeAyarla(yeni, _yeniNotSabit);
                    _seciliNot = yeni;
                    Durum($"\"{baslik}\" eklendi.");
                }
                else
                {
                    _depo.Guncelle(_seciliNot, baslik, icerik, rtf, kategori);
                    Durum($"\"{baslik}\" güncellendi.");
                }
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                MessageBox.Show(ex.Message, "Kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            EditorDurumunuAyarla(degisti: false);
            TarihleriGoster(_seciliNot);
            ListeyiYenile();
            OtomatikKaydet();
            return true;
        }

        private void SabitlemeDegisti()
        {
            _chkSabitle.Text = _chkSabitle.Checked ? "📌 Sabitlendi" : "📌 Sabitle";
            if (_ekranDolduruluyor) return;

            if (_seciliNot == null)
            {
                _yeniNotSabit = _chkSabitle.Checked; // yeni not kaydedilince uygulanacak
                return;
            }

            _depo.SabitlemeAyarla(_seciliNot, _chkSabitle.Checked);
            ListeyiYenile();
            OtomatikKaydet();
            Durum(_chkSabitle.Checked ? "Not sabitlendi: listede hep en üstte." : "Sabitleme kaldırıldı.");
        }

        private void RenkSec(NotRengi renk)
        {
            if (_gorunum == NotGorunumu.CopKutusu) return;

            RenkSeciminiGoster(renk);

            if (_seciliNot == null)
            {
                _yeniNotRengi = renk;
                return;
            }

            _depo.RenkAyarla(_seciliNot, renk);
            ListeyiYenile();
            OtomatikKaydet();
        }

        private void RenkSeciminiGoster(NotRengi renk)
        {
            foreach (RenkDugmesi dugme in _renkPaneli.Controls.OfType<RenkDugmesi>())
            {
                dugme.Secili = dugme.Renk == renk;
            }
        }

        /// <summary>Notu çöp kutusuna taşır. Geri alınabildiği için onay sorulmaz.</summary>
        private void NotuCopeTasi()
        {
            if (_seciliNot == null || _seciliNot.Silindi)
            {
                MessageBox.Show("Çöp kutusuna taşımak için listeden bir not seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string baslik = _seciliNot.Baslik;
            _depo.CopeTasi(_seciliNot);
            EditoruTemizle();
            ListeyiYenile();
            OtomatikKaydet();
            Durum($"\"{baslik}\" çöp kutusuna taşındı. Geri almak için Çöp Kutusu'na bakın.");
        }

        private void NotuGeriYukle()
        {
            if (_seciliNot == null || !_seciliNot.Silindi) return;

            string baslik = _seciliNot.Baslik;
            _depo.GeriYukle(_seciliNot);
            EditoruTemizle();
            ListeyiYenile();
            OtomatikKaydet();
            Durum($"\"{baslik}\" geri yüklendi.");
        }

        private void NotuKaliciSil()
        {
            if (_seciliNot == null) return;

            if (MessageBox.Show($"\"{_seciliNot.Baslik}\" kalıcı olarak silinsin mi?\nBu işlem geri alınamaz.", "Kalıcı olarak sil",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            string baslik = _seciliNot.Baslik;
            _depo.Sil(_seciliNot);
            EditoruTemizle();
            ListeyiYenile();
            OtomatikKaydet();
            Durum($"\"{baslik}\" kalıcı olarak silindi.");
        }

        private void CopuBosalt()
        {
            int sayi = _depo.CopSayi;
            if (sayi == 0)
            {
                MessageBox.Show("Çöp kutusu zaten boş.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show($"Çöp kutusundaki {sayi} not kalıcı olarak silinsin mi?\nBu işlem geri alınamaz.", "Çöp kutusunu boşalt",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            if (_seciliNot?.Silindi == true) EditoruTemizle();
            _depo.CopuBosalt();
            ListeyiYenile();
            OtomatikKaydet();
            Durum($"{sayi} not kalıcı olarak silindi.");
        }

        // =====================================================================
        // Dışa / içe aktarma
        // =====================================================================

        private void TxtDisaAktar()
        {
            if (_seciliNot == null || (_editorDegisti && _gorunum == NotGorunumu.Notlar))
            {
                if (_gorunum == NotGorunumu.CopKutusu) return;

                // Kaydedilmemiş not dışa aktarılırsa eski hâli yazılır; önce kaydetmeyi öner
                if (MessageBox.Show("Dışa aktarmadan önce not kaydedilmeli. Şimdi kaydedilsin mi?", ".txt Dışa Aktar",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes || !NotuKaydet())
                {
                    return;
                }
            }

            Not not1 = _seciliNot!;
            using var pencere = new SaveFileDialog
            {
                Filter = "Metin dosyası (*.txt)|*.txt",
                FileName = TxtDisaAktarici.DosyaAdiOner(not1)
            };
            if (pencere.ShowDialog() != DialogResult.OK) return;

            try
            {
                TxtDisaAktarici.DisaAktar(not1, pencere.FileName);
                Durum($"Not dışa aktarıldı: {pencere.FileName}");
                MessageBox.Show("Not .txt dosyası olarak kaydedildi.", "Dışa aktarıldı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show($"Dosya yazılamadı:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TumunuDisaAktar()
        {
            if (_depo.Sayi == 0)
            {
                MessageBox.Show("Dışa aktarılacak not yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var pencere = new SaveFileDialog
            {
                Filter = "JSON dosyası (*.json)|*.json|XML dosyası (*.xml)|*.xml",
                FileName = $"notlar_yedek_{DateTime.Now:yyyyMMdd}"
            };
            if (pencere.ShowDialog() != DialogResult.OK) return;

            try
            {
                NotKaydedici kaydedici = NotKaydedici.UzantiyaGore(pencere.FileName); // .xml → XML, diğer → JSON
                kaydedici.Kaydet(pencere.FileName, _depo.Notlar);
                Durum($"{_depo.Sayi} not dışa aktarıldı ({kaydedici.Uzanti}).");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                MessageBox.Show($"Dışa aktarılamadı:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void IceAktar()
        {
            if (!DegisikliklerIcinOnayAl()) return;

            using var pencere = new OpenFileDialog
            {
                Filter = "Not dosyaları (*.json;*.xml)|*.json;*.xml|JSON dosyası (*.json)|*.json|XML dosyası (*.xml)|*.xml"
            };
            if (pencere.ShowDialog() != DialogResult.OK) return;

            try
            {
                List<Not> gelenler = NotKaydedici.UzantiyaGore(pencere.FileName).Yukle(pencere.FileName);
                int eklenen = _depo.IceAktar(gelenler);

                ListeyiYenile();
                OtomatikKaydet();
                MessageBox.Show($"{gelenler.Count} nottan {eklenen} tanesi eklendi." +
                                (gelenler.Count > eklenen ? $"\n{gelenler.Count - eklenen} not zaten defterde olduğu için atlandı." : ""),
                    "İçe aktarıldı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (FileNotFoundException)
            {
                MessageBox.Show("Seçilen dosya bulunamadı.", "Dosya bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (NotDosyasiBozukException ex)
            {
                MessageBox.Show($"Dosya okunamadı:\n{ex.Message}", "Bozuk dosya", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show($"Dosya okunamadı:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void VeriKlasorunuAc()
        {
            try
            {
                string klasor = Path.GetDirectoryName(_veriYolu)!;
                Directory.CreateDirectory(klasor);
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{klasor}\"") { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
            {
                MessageBox.Show($"Klasör açılamadı:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =====================================================================
        // Liste, görünüm, filtre ve düzenleyici
        // =====================================================================

        private void ListeyiYenile()
        {
            string? kategori = _cmbKategoriFiltre.SelectedItem as string;
            if (kategori == TumKategoriler) kategori = null;

            string aranan = _txtAra.Text.Trim();
            List<Not> notlar = _depo.Filtrele(aranan, kategori, _gorunum, _ayarlar.Siralama);

            _listeGuncelleniyor = true;
            _lstNotlar.BeginUpdate();
            _lstNotlar.Items.Clear();
            foreach (Not n in notlar) _lstNotlar.Items.Add(n);
            if (_seciliNot != null && notlar.Contains(_seciliNot)) _lstNotlar.SelectedItem = _seciliNot;
            _lstNotlar.EndUpdate();
            _listeGuncelleniyor = false;

            bool filtreVar = aranan.Length > 0 || kategori != null;
            _lstNotlar.BosMetni = _gorunum == NotGorunumu.CopKutusu
                ? (filtreVar ? "Aramaya uyan not yok" : "Çöp kutusu boş")
                : (filtreVar ? "Aramaya uyan not yok" : "Henüz not yok\n\"＋ Yeni Not\" ile başlayın");
            _lstNotlar.Invalidate();

            SayiyiGuncelle(gosterilen: notlar.Count);
        }

        private void GorunumuDegistir(NotGorunumu yeni)
        {
            if (yeni == _gorunum) return;

            if (!DegisikliklerIcinOnayAl())
            {
                // Vazgeçildi: eski düğmeyi tekrar işaretle
                (_gorunum == NotGorunumu.Notlar ? _rdoNotlar : _rdoCop).Checked = true;
                return;
            }

            _gorunum = yeni;
            bool cop = yeni == NotGorunumu.CopKutusu;
            _btnYeni.Visible = !cop;
            _btnCopuBosalt.Visible = cop;
            _cmbSiralama.Enabled = !cop;

            EditoruTemizle();
            ListeyiYenile();
            Durum(cop ? "Çöp kutusu: notu seçip geri yükleyebilir veya kalıcı olarak silebilirsiniz." : "Notlar");
        }

        private void CmbSiralama_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (_cmbSiralama.SelectedIndex < 0) return;

            _ayarlar.Siralama = (NotSiralama)_cmbSiralama.SelectedIndex;
            _ayarDeposu.Kaydet(_ayarlar);

            foreach (ToolStripMenuItem oge in _mnuSiralama.DropDownItems.OfType<ToolStripMenuItem>())
            {
                oge.Checked = oge.Tag is NotSiralama s && s == _ayarlar.Siralama;
            }
            ListeyiYenile();
        }

        private void KategorileriYenile()
        {
            List<string> kategoriler = _depo.Kategoriler();

            // Filtre listesi (seçim korunur)
            string? oncekiFiltre = _cmbKategoriFiltre.SelectedItem as string;
            _cmbKategoriFiltre.BeginUpdate();
            _cmbKategoriFiltre.Items.Clear();
            _cmbKategoriFiltre.Items.Add(TumKategoriler);
            foreach (string k in kategoriler) _cmbKategoriFiltre.Items.Add(k);
            _cmbKategoriFiltre.SelectedItem = oncekiFiltre != null && _cmbKategoriFiltre.Items.Contains(oncekiFiltre)
                ? oncekiFiltre
                : TumKategoriler;
            _cmbKategoriFiltre.EndUpdate();

            // Düzenleyicideki kategori önerileri (yazılan metin korunur)
            bool eskiDurum = _ekranDolduruluyor;
            _ekranDolduruluyor = true;
            string yazilan = _cmbKategori.Text;
            _cmbKategori.Items.Clear();
            foreach (string k in kategoriler) _cmbKategori.Items.Add(k);
            _cmbKategori.Text = yazilan;
            _ekranDolduruluyor = eskiDurum;
        }

        private void LstNotlar_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (_listeGuncelleniyor) return;
            if (_lstNotlar.SelectedItem is not Not secilen || secilen == _seciliNot) return;

            if (!DegisikliklerIcinOnayAl())
            {
                // Kullanıcı vazgeçti: eski seçime geri dön
                _listeGuncelleniyor = true;
                if (_seciliNot != null && _lstNotlar.Items.Contains(_seciliNot)) _lstNotlar.SelectedItem = _seciliNot;
                else _lstNotlar.ClearSelected();
                _listeGuncelleniyor = false;
                return;
            }

            NotuGoster(secilen);
        }

        private void LstNotlar_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Delete || _seciliNot == null) return;

            if (_gorunum == NotGorunumu.CopKutusu) NotuKaliciSil();
            else NotuCopeTasi();
            e.Handled = true;
        }

        /// <summary>Not listesinde sağ tık menüsü: seçili nota göre seçenekler oluşturulur.</summary>
        private void BaglamMenusu_Opening(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            _baglamMenusu.Items.Clear();
            if (_seciliNot == null)
            {
                e.Cancel = true;
                return;
            }

            if (_gorunum == NotGorunumu.CopKutusu)
            {
                _baglamMenusu.Items.Add("↩  Geri yükle", null, (s, a) => NotuGeriYukle());
                _baglamMenusu.Items.Add("Kalıcı olarak sil", null, (s, a) => NotuKaliciSil());
            }
            else
            {
                Not notu = _seciliNot;
                _baglamMenusu.Items.Add(notu.Sabitlendi ? "📌  Sabitlemeyi kaldır" : "📌  Sabitle", null,
                    (s, a) => _chkSabitle.Checked = !notu.Sabitlendi);

                var renkMenusu = new ToolStripMenuItem("Renk");
                foreach (NotRengi renk in NotRenkleri.Tumu)
                {
                    Bitmap? kare = renk == NotRengi.Yok ? null : RenkKaresi(NotRenkleri.RenkOf(renk));
                    var oge = new ToolStripMenuItem(NotRenkleri.AdOf(renk), kare, (s, a) => RenkSec(renk))
                    {
                        Checked = notu.Renk == renk
                    };
                    renkMenusu.DropDownItems.Add(oge);
                }
                _baglamMenusu.Items.Add(renkMenusu);
                _baglamMenusu.Items.Add(new ToolStripSeparator());
                _baglamMenusu.Items.Add(".txt olarak dışa aktar", null, (s, a) => TxtDisaAktar());
                _baglamMenusu.Items.Add(new ToolStripSeparator());
                _baglamMenusu.Items.Add("🗑  Çöp kutusuna taşı", null, (s, a) => NotuCopeTasi());
            }

            OgeRenkleriniAyarla(_baglamMenusu.Items, _ayarlar.Tema);
        }

        private void NotuGoster(Not notu)
        {
            _ekranDolduruluyor = true;
            _seciliNot = notu;
            _txtBaslik.Text = notu.Baslik;
            _cmbKategori.Text = notu.Kategori;
            _chkSabitle.Checked = notu.Sabitlendi;
            RenkSeciminiGoster(notu.Renk);

            try
            {
                if (notu.IcerikRtf.Length > 0) _rtbIcerik.Rtf = RtfRenkDuzeltici.TemayaUyarla(notu.IcerikRtf, _ayarlar.Tema);
                else _rtbIcerik.Text = notu.Icerik;
            }
            catch (ArgumentException)
            {
                _rtbIcerik.Text = notu.Icerik; // RTF bozuksa düz metni göster
            }

            _ekranDolduruluyor = false;
            EditorDurumunuAyarla(degisti: false);
            TarihleriGoster(notu);
            SayaciGuncelle();
        }

        private void EditoruTemizle()
        {
            _ekranDolduruluyor = true;
            _seciliNot = null;
            _txtBaslik.Clear();
            _cmbKategori.Text = "";
            _rtbIcerik.Clear();
            _chkSabitle.Checked = false;
            _yeniNotRengi = NotRengi.Yok;
            _yeniNotSabit = false;
            RenkSeciminiGoster(NotRengi.Yok);
            _ekranDolduruluyor = false;

            EditorDurumunuAyarla(degisti: false);
            TarihleriGoster(null);
            SayaciGuncelle();
        }

        private void TarihleriGoster(Not? notu)
        {
            if (notu == null)
            {
                _lblTarihler.Text = _gorunum == NotGorunumu.CopKutusu
                    ? "Geri yüklemek veya silmek için listeden bir not seçin"
                    : "Yeni not (henüz kaydedilmedi)";
                return;
            }

            _lblTarihler.Text = $"Oluşturulma: {notu.OlusturmaTarihi:dd.MM.yyyy HH:mm}     " +
                                $"Son düzenleme: {notu.DuzenlemeTarihi:dd.MM.yyyy HH:mm} ({TarihYardimcisi.Goreli(notu.DuzenlemeTarihi)})";
        }

        private void EditorDegisti()
        {
            if (_ekranDolduruluyor) return;
            EditorDurumunuAyarla(degisti: true);
        }

        /// <summary>
        /// Düzenleyicinin durumunu ayarlar: kaydedilmemiş değişiklik varsa başlığa * ekler,
        /// çöp kutusu görünümünde alanları salt okunur yapar ve doğru butonları gösterir.
        /// </summary>
        private void EditorDurumunuAyarla(bool degisti)
        {
            _editorDegisti = degisti;
            string notAdi = _seciliNot?.Baslik ?? "Yeni not";
            Text = $"{(degisti ? "* " : "")}{notAdi} - Not Defteri - YMH219";

            bool cop = _gorunum == NotGorunumu.CopKutusu;
            bool notVar = _seciliNot != null;

            _txtBaslik.ReadOnly = cop;
            _rtbIcerik.ReadOnly = cop;
            _cmbKategori.Enabled = !cop;
            _chkSabitle.Enabled = !cop;
            _renkPaneli.Enabled = !cop;
            _bicimCubugu.Enabled = !cop;
            _lblCopBilgi.Visible = cop && notVar;

            _btnKaydet.Visible = !cop;
            _btnSil.Visible = !cop;
            _btnSil.Enabled = notVar;
            _btnGeriYukle.Visible = cop;
            _btnKaliciSil.Visible = cop;
            _btnGeriYukle.Enabled = notVar;
            _btnKaliciSil.Enabled = notVar;
            _btnTxt.Enabled = !cop || notVar;
        }

        /// <summary>
        /// Düzenleyicide kaydedilmemiş değişiklik varsa kullanıcıya sorar.
        /// true: devam edilebilir (kaydedildi veya vazgeçildi), false: işlem iptal.
        /// </summary>
        private bool DegisikliklerIcinOnayAl()
        {
            if (!_editorDegisti) return true;

            DialogResult cevap = MessageBox.Show("Bu notta kaydedilmemiş değişiklikler var. Kaydedilsin mi?",
                "Kaydedilmemiş değişiklik", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

            return cevap switch
            {
                DialogResult.Yes => NotuKaydet(),
                DialogResult.No => true,
                _ => false
            };
        }

        // =====================================================================
        // Biçimlendirme (RichTextBox)
        // =====================================================================

        private bool Duzenlenebilir => _gorunum == NotGorunumu.Notlar;

        /// <summary>Seçili yazıya kalın/italik/altı çizili/üstü çizili ekler veya kaldırır.</summary>
        private void BicimDegistir(FontStyle stil)
        {
            if (!Duzenlenebilir) return;
            Font mevcut = _rtbIcerik.SelectionFont ?? _rtbIcerik.Font; // karışık seçimde null gelebilir
            _rtbIcerik.SelectionFont = new Font(mevcut, mevcut.Style ^ stil); // ^ : varsa kaldır, yoksa ekle
            BicimSonrasi();
        }

        private void YaziBoyutuAyarla(float boyut)
        {
            if (!Duzenlenebilir) return;
            Font mevcut = _rtbIcerik.SelectionFont ?? _rtbIcerik.Font;
            _rtbIcerik.SelectionFont = new Font(mevcut.FontFamily, boyut, mevcut.Style);
            BicimSonrasi();
        }

        /// <param name="renk">null: temanın varsayılan yazı rengi.</param>
        private void YaziRengiAyarla(Color? renk)
        {
            if (!Duzenlenebilir) return;
            _rtbIcerik.SelectionColor = renk ?? _ayarlar.Tema.Metin;
            BicimSonrasi();
        }

        /// <param name="renk">null: vurguyu kaldır.</param>
        private void VurguAyarla(Color? renk)
        {
            if (!Duzenlenebilir) return;

            if (renk == null)
            {
                _rtbIcerik.SelectionBackColor = _rtbIcerik.BackColor;
            }
            else
            {
                _rtbIcerik.SelectionBackColor = renk.Value;
                _rtbIcerik.SelectionColor = Color.FromArgb(25, 25, 25); // açık vurgu üzerinde koyu yazı okunur
            }
            BicimSonrasi();
        }

        private void MaddeIsaretiDegistir()
        {
            if (!Duzenlenebilir) return;
            _rtbIcerik.SelectionBullet = !_rtbIcerik.SelectionBullet;
            BicimSonrasi();
        }

        private void HizalamaAyarla(HorizontalAlignment hizalama)
        {
            if (!Duzenlenebilir) return;
            _rtbIcerik.SelectionAlignment = hizalama;
            BicimSonrasi();
        }

        private void BicimiTemizle()
        {
            if (!Duzenlenebilir) return;
            _rtbIcerik.SelectionFont = _rtbIcerik.Font;
            _rtbIcerik.SelectionColor = _ayarlar.Tema.Metin;
            _rtbIcerik.SelectionBackColor = _rtbIcerik.BackColor;
            _rtbIcerik.SelectionBullet = false;
            _rtbIcerik.SelectionAlignment = HorizontalAlignment.Left;
            BicimSonrasi();
        }

        private void BicimSonrasi()
        {
            _rtbIcerik.Focus();
            EditorDegisti(); // biçim değişikliği TextChanged tetiklemez
            YaziBoyutunuGoster();
        }

        /// <summary>İmlecin bulunduğu yazının boyutunu araç çubuğunda gösterir.</summary>
        private void YaziBoyutunuGoster()
        {
            Font? yazi = _rtbIcerik.SelectionFont;
            bool eski = _ekranDolduruluyor;
            _ekranDolduruluyor = true;
            string boyut = yazi == null ? "" : Math.Round(yazi.SizeInPoints).ToString();
            _cmbYaziBoyutu.SelectedItem = _cmbYaziBoyutu.Items.Contains(boyut) ? boyut : null;
            _ekranDolduruluyor = eski;
        }

        private void SayaciGuncelle()
        {
            string metin = _rtbIcerik.Text;
            int kelime = Not.KelimeSay(metin);
            int karakter = metin.Length;
            int dakika = Math.Max(1, (int)Math.Ceiling(kelime / 200.0)); // ortalama okuma hızı: 200 kelime/dk
            _lblSayac.Text = kelime == 0 ? "0 kelime" : $"{kelime} kelime  •  {karakter} karakter  •  ~{dakika} dk okuma";
        }

        // =====================================================================
        // Yardımcılar
        // =====================================================================

        private void Durum(string metin) => _lblDurum.Text = metin;

        private void SayiyiGuncelle(int? gosterilen = null)
        {
            int aktif = _depo.AktifSayi;
            int cop = _depo.CopSayi;
            int liste = gosterilen ?? _lstNotlar.Items.Count;
            int toplam = _gorunum == NotGorunumu.CopKutusu ? cop : aktif;

            _rdoNotlar.Text = $"Notlar ({aktif})";
            _rdoCop.Text = $"Çöp Kutusu ({cop})";
            _lblSayi.Text = liste == toplam ? $"{aktif} not  •  {cop} çöpte" : $"{liste} / {toplam} not gösteriliyor";
        }

        private void Kisayollar()
        {
            MessageBox.Show(
                "Ctrl+N\tYeni not\n" +
                "Ctrl+S\tNotu kaydet\n" +
                "Ctrl+Shift+S\tTüm notları dosyaya kaydet\n" +
                "Ctrl+E\t.txt olarak dışa aktar\n" +
                "Ctrl+F\tAra\n" +
                "Ctrl+P\tSabitle / kaldır\n" +
                "Ctrl+B / I / U\tKalın / İtalik / Altı çizili\n" +
                "Ctrl+L\tMadde işaretli liste\n" +
                "Ctrl+T\tKoyu / açık tema\n" +
                "Ctrl+1 / Ctrl+2\tNotlar / Çöp kutusu\n" +
                "Delete\tSeçili notu çöpe taşı (çöpte: kalıcı sil)\n" +
                "F5\tDosyadan yeniden yükle",
                "Kısayollar", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void Hakkinda()
        {
            MessageBox.Show(
                "Not Defteri - YMH219 Nesne Tabanlı Programlama\n\n" +
                $"Notların saklandığı dosya:\n{_veriYolu}\n\n" +
                "Notlar JSON biçiminde serileştirilerek saklanır ve uygulama açılışında otomatik yüklenir.",
                "Hakkında", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            // 1) Düzenleyicide kaydedilmemiş not
            if (!DegisikliklerIcinOnayAl())
            {
                e.Cancel = true;
                return;
            }

            // 2) Otomatik kaydetme kapalıyken dosyaya yazılmamış değişiklikler
            if (_depo.KaydedilmemisDegisiklikVar)
            {
                DialogResult cevap = MessageBox.Show("Notlarda dosyaya kaydedilmemiş değişiklikler var. Çıkmadan önce kaydedilsin mi?",
                    "Çıkış", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

                if (cevap == DialogResult.Cancel || (cevap == DialogResult.Yes && !DosyayaKaydet(sessiz: true)))
                {
                    e.Cancel = true;
                    return;
                }
            }

            _ayarDeposu.Kaydet(_ayarlar);
        }
    }
}
