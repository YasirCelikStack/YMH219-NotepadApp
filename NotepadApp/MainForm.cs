using System.Diagnostics;

namespace NotepadApp
{
    /// <summary>
    /// Ana pencere: solda not listesi (arama + kategori filtresi), sağda düzenleyici.
    /// Notlar AppData klasöründeki notlar.json dosyasında saklanır ve açılışta otomatik yüklenir.
    /// </summary>
    public class MainForm : Form
    {
        private const string TumKategoriler = "(Tüm kategoriler)";

        // ---------- Veri ve dosya ----------
        private readonly NotDeposu _depo = new();
        private readonly NotKaydedici _kaydedici = new JsonNotKaydedici();
        private readonly string _veriYolu = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YMH219-NotepadApp", "notlar.json");

        // ---------- Durum ----------
        private Not? _seciliNot;            // düzenleyicide açık olan not (null = yeni not)
        private bool _editorDegisti;        // düzenleyicide kaydedilmemiş değişiklik var mı
        private bool _ekranDolduruluyor;    // programın kendisi alanları doldururken "değişti" sayma
        private bool _listeGuncelleniyor;   // liste yenilenirken seçim olayını yok say

        // ---------- Menü ----------
        private readonly MenuStrip _menu = new();
        private readonly ToolStripMenuItem _mnuOtomatikKaydet = new("Otomatik kaydet") { CheckOnClick = true, Checked = true };

        // ---------- Sol panel: liste ----------
        private readonly TextBox _txtAra = new() { Dock = DockStyle.Top, PlaceholderText = "🔍 Ara (başlık, içerik, kategori)" };
        private readonly ComboBox _cmbKategoriFiltre = new() { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ListBox _lstNotlar = new() { Dock = DockStyle.Fill, IntegralHeight = false, Font = new Font("Segoe UI", 10) };
        private readonly Button _btnYeni = new() { Text = "+ Yeni Not", Dock = DockStyle.Bottom, Height = 34 };

        // ---------- Sağ panel: düzenleyici ----------
        private readonly TextBox _txtBaslik = new() { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 13, FontStyle.Bold), MaxLength = Not.BaslikMaksUzunluk, PlaceholderText = "Başlık" };
        private readonly ComboBox _cmbKategori = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 10) };
        private readonly ToolStrip _bicimCubugu = new() { GripStyle = ToolStripGripStyle.Hidden, Dock = DockStyle.Top };
        private readonly RichTextBox _rtbIcerik = new() { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 11), AcceptsTab = true, BorderStyle = BorderStyle.None };
        private readonly Label _lblTarihler = new() { Dock = DockStyle.Bottom, Height = 22, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft };
        private readonly Button _btnKaydet = new() { Text = "💾 Kaydet (Ctrl+S)", Width = 140, Height = 32 };
        private readonly Button _btnSil = new() { Text = "🗑 Sil", Width = 80, Height = 32 };
        private readonly Button _btnTxt = new() { Text = "📄 .txt Dışa Aktar", Width = 140, Height = 32 };

        // ---------- Durum çubuğu ----------
        private readonly StatusStrip _durumCubugu = new();
        private readonly ToolStripStatusLabel _lblDurum = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        private readonly ToolStripStatusLabel _lblSayi = new();
        private readonly ToolStripStatusLabel _lblSonKayit = new();

        public MainForm()
        {
            Text = "Not Defteri - YMH219";
            Size = new Size(1000, 640);
            MinimumSize = new Size(760, 460);
            StartPosition = FormStartPosition.CenterScreen;

            MenuyuOlustur();
            ArayuzuOlustur();
            OlaylariBagla();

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
            dosya.DropDownItems.Add(MenuOgesi("Notu Sil", Keys.None, (s, e) => NotuSil()));
            dosya.DropDownItems.Add(new ToolStripSeparator());
            dosya.DropDownItems.Add(MenuOgesi("Tüm Notları Dosyaya Kaydet", Keys.Control | Keys.Shift | Keys.S, (s, e) => DosyayaKaydet(sessiz: false)));
            dosya.DropDownItems.Add(MenuOgesi("Notları Dosyadan Yeniden Yükle", Keys.F5, (s, e) => YenidenYukle()));
            dosya.DropDownItems.Add(new ToolStripSeparator());
            dosya.DropDownItems.Add(MenuOgesi("Notu .txt Olarak Dışa Aktar...", Keys.Control | Keys.E, (s, e) => TxtDisaAktar()));
            dosya.DropDownItems.Add(MenuOgesi("Tüm Notları Dışa Aktar (JSON / XML)...", Keys.None, (s, e) => TumunuDisaAktar()));
            dosya.DropDownItems.Add(MenuOgesi("Notları İçe Aktar (JSON / XML)...", Keys.None, (s, e) => IceAktar()));
            dosya.DropDownItems.Add(new ToolStripSeparator());
            dosya.DropDownItems.Add(MenuOgesi("Veri Klasörünü Aç", Keys.None, (s, e) => VeriKlasorunuAc()));
            dosya.DropDownItems.Add(MenuOgesi("Çıkış", Keys.Alt | Keys.F4, (s, e) => Close()));

            var duzen = new ToolStripMenuItem("Dü&zen");
            duzen.DropDownItems.Add(MenuOgesi("Kalın", Keys.Control | Keys.B, (s, e) => BicimDegistir(FontStyle.Bold)));
            duzen.DropDownItems.Add(MenuOgesi("İtalik", Keys.Control | Keys.I, (s, e) => BicimDegistir(FontStyle.Italic)));
            duzen.DropDownItems.Add(MenuOgesi("Altı Çizili", Keys.Control | Keys.U, (s, e) => BicimDegistir(FontStyle.Underline)));
            duzen.DropDownItems.Add(MenuOgesi("Biçimi Temizle", Keys.None, (s, e) => BicimiTemizle()));
            duzen.DropDownItems.Add(new ToolStripSeparator());
            duzen.DropDownItems.Add(MenuOgesi("Ara", Keys.Control | Keys.F, (s, e) => _txtAra.Focus()));

            var ayarlar = new ToolStripMenuItem("&Ayarlar");
            ayarlar.DropDownItems.Add(_mnuOtomatikKaydet);

            var yardim = new ToolStripMenuItem("&Yardım");
            yardim.DropDownItems.Add(MenuOgesi("Hakkında", Keys.None, (s, e) => Hakkinda()));

            _menu.Items.AddRange(new ToolStripItem[] { dosya, duzen, ayarlar, yardim });
            MainMenuStrip = _menu;
        }

        private static ToolStripMenuItem MenuOgesi(string metin, Keys kisayol, EventHandler tiklama)
        {
            var oge = new ToolStripMenuItem(metin, null, tiklama);
            if (kisayol != Keys.None) oge.ShortcutKeys = kisayol;
            return oge;
        }

        private void ArayuzuOlustur()
        {
            // --- Sol panel ---
            var solPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            var filtreAraligi = new Panel { Dock = DockStyle.Top, Height = 6 };
            solPanel.Controls.Add(_lstNotlar);
            solPanel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 6 });
            solPanel.Controls.Add(_cmbKategoriFiltre);
            solPanel.Controls.Add(filtreAraligi);
            solPanel.Controls.Add(_txtAra);
            solPanel.Controls.Add(_btnYeni);

            // --- Sağ panel: başlık ve kategori satırı ---
            var ustSatir = new TableLayoutPanel { Dock = DockStyle.Top, Height = 40, ColumnCount = 4, Padding = new Padding(0, 4, 0, 4) };
            ustSatir.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ustSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
            ustSatir.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ustSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
            ustSatir.Controls.Add(Etiket("Başlık:"), 0, 0);
            ustSatir.Controls.Add(_txtBaslik, 1, 0);
            ustSatir.Controls.Add(Etiket("Kategori:"), 2, 0);
            ustSatir.Controls.Add(_cmbKategori, 3, 0);

            // --- Biçimlendirme çubuğu ---
            _bicimCubugu.Items.Add(BicimDugmesi("K", "Kalın (Ctrl+B)", FontStyle.Bold));
            _bicimCubugu.Items.Add(BicimDugmesi("İ", "İtalik (Ctrl+I)", FontStyle.Italic));
            _bicimCubugu.Items.Add(BicimDugmesi("A", "Altı çizili (Ctrl+U)", FontStyle.Underline));
            _bicimCubugu.Items.Add(new ToolStripSeparator());
            _bicimCubugu.Items.Add(new ToolStripButton("Biçimi temizle", null, (s, e) => BicimiTemizle()));

            var editorCercevesi = new Panel { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(4) };
            editorCercevesi.Controls.Add(_rtbIcerik);

            var altButonlar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, Padding = new Padding(0, 4, 0, 0) };
            altButonlar.Controls.AddRange(new Control[] { _btnKaydet, _btnSil, _btnTxt });

            var sagPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            sagPanel.Controls.Add(editorCercevesi);   // Fill önce
            sagPanel.Controls.Add(_bicimCubugu);
            sagPanel.Controls.Add(ustSatir);
            sagPanel.Controls.Add(_lblTarihler);
            sagPanel.Controls.Add(altButonlar);

            // --- Bölücü (sol | sağ) ---
            var bolucu = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1 };
            bolucu.Panel1.Controls.Add(solPanel);
            bolucu.Panel2.Controls.Add(sagPanel);

            // --- Durum çubuğu ---
            _durumCubugu.Items.AddRange(new ToolStripItem[] { _lblDurum, _lblSayi, new ToolStripSeparator(), _lblSonKayit });

            Controls.Add(bolucu);
            Controls.Add(_durumCubugu);
            Controls.Add(_menu);

            // Bölücü konumu ancak form boyutu belli olunca ayarlanabilir
            Shown += (s, e) => bolucu.SplitterDistance = 320;
        }

        private static Label Etiket(string metin) =>
            new() { Text = metin, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 4, 0) };

        private ToolStripButton BicimDugmesi(string metin, string ipucu, FontStyle stil)
        {
            return new ToolStripButton(metin, null, (s, e) => BicimDegistir(stil))
            {
                ToolTipText = ipucu,
                Font = new Font("Segoe UI", 9, stil),
                Width = 28
            };
        }

        private void OlaylariBagla()
        {
            _btnYeni.Click += (s, e) => YeniNot();
            _btnKaydet.Click += (s, e) => NotuKaydet();
            _btnSil.Click += (s, e) => NotuSil();
            _btnTxt.Click += (s, e) => TxtDisaAktar();

            _txtAra.TextChanged += (s, e) => ListeyiYenile();
            _cmbKategoriFiltre.SelectedIndexChanged += (s, e) => ListeyiYenile();
            _lstNotlar.SelectedIndexChanged += LstNotlar_SelectedIndexChanged;

            // Düzenleyicide bir şey değişince "kaydedilmedi" işareti
            _txtBaslik.TextChanged += (s, e) => EditorDegisti();
            _cmbKategori.TextChanged += (s, e) => EditorDegisti();
            _rtbIcerik.TextChanged += (s, e) => EditorDegisti();

            _depo.Degisti += () =>
            {
                KategorileriYenile();
                SayiyiGuncelle();
            };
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
            if (_mnuOtomatikKaydet.Checked) DosyayaKaydet(sessiz: true);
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
        // Not işlemleri (yeni / kaydet / sil)
        // =====================================================================

        private void YeniNot()
        {
            if (!DegisikliklerIcinOnayAl()) return;

            EditoruTemizle();
            _lstNotlar.ClearSelected();
            _txtBaslik.Focus();
            Durum("Yeni not: başlık ve içerik yazıp Kaydet'e basın.");
        }

        /// <summary>Düzenleyicideki notu kaydeder (yeniyse ekler, varsa günceller). Başarılıysa true döner.</summary>
        private bool NotuKaydet()
        {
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
                    _seciliNot = _depo.Ekle(baslik, icerik, rtf, kategori);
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

        private void NotuSil()
        {
            if (_seciliNot == null)
            {
                MessageBox.Show("Silmek için listeden bir not seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show($"\"{_seciliNot.Baslik}\" notu silinsin mi?\nBu işlem geri alınamaz.", "Notu sil",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            string baslik = _seciliNot.Baslik;
            _depo.Sil(_seciliNot);
            EditoruTemizle();
            ListeyiYenile();
            OtomatikKaydet();
            Durum($"\"{baslik}\" silindi.");
        }

        // =====================================================================
        // Dışa / içe aktarma
        // =====================================================================

        private void TxtDisaAktar()
        {
            if (_seciliNot == null || _editorDegisti)
            {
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
        // Liste, filtre ve düzenleyici
        // =====================================================================

        private void ListeyiYenile()
        {
            string? kategori = _cmbKategoriFiltre.SelectedItem as string;
            if (kategori == TumKategoriler) kategori = null;

            List<Not> notlar = _depo.Filtrele(_txtAra.Text.Trim(), kategori);

            _listeGuncelleniyor = true;
            _lstNotlar.BeginUpdate();
            _lstNotlar.Items.Clear();
            foreach (Not n in notlar) _lstNotlar.Items.Add(n);
            if (_seciliNot != null && notlar.Contains(_seciliNot)) _lstNotlar.SelectedItem = _seciliNot;
            _lstNotlar.EndUpdate();
            _listeGuncelleniyor = false;

            SayiyiGuncelle(gosterilen: notlar.Count);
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

        private void NotuGoster(Not notu)
        {
            _ekranDolduruluyor = true;
            _seciliNot = notu;
            _txtBaslik.Text = notu.Baslik;
            _cmbKategori.Text = notu.Kategori;

            try
            {
                if (notu.IcerikRtf.Length > 0) _rtbIcerik.Rtf = notu.IcerikRtf;
                else _rtbIcerik.Text = notu.Icerik;
            }
            catch (ArgumentException)
            {
                _rtbIcerik.Text = notu.Icerik; // RTF bozuksa düz metni göster
            }

            _ekranDolduruluyor = false;
            EditorDurumunuAyarla(degisti: false);
            TarihleriGoster(notu);
        }

        private void EditoruTemizle()
        {
            _ekranDolduruluyor = true;
            _seciliNot = null;
            _txtBaslik.Clear();
            _cmbKategori.Text = "";
            _rtbIcerik.Clear();
            _ekranDolduruluyor = false;

            EditorDurumunuAyarla(degisti: false);
            _lblTarihler.Text = "Yeni not (henüz kaydedilmedi)";
        }

        private void TarihleriGoster(Not? notu)
        {
            _lblTarihler.Text = notu == null
                ? "Yeni not (henüz kaydedilmedi)"
                : $"Oluşturulma: {notu.OlusturmaTarihi:dd.MM.yyyy HH:mm}     Son düzenleme: {notu.DuzenlemeTarihi:dd.MM.yyyy HH:mm}";
        }

        private void EditorDegisti()
        {
            if (_ekranDolduruluyor) return;
            EditorDurumunuAyarla(degisti: true);
        }

        /// <summary>Kaydedilmemiş değişiklik varsa pencere başlığına * ekler.</summary>
        private void EditorDurumunuAyarla(bool degisti)
        {
            _editorDegisti = degisti;
            string notAdi = _seciliNot?.Baslik ?? "Yeni not";
            Text = $"{(degisti ? "* " : "")}{notAdi} - Not Defteri - YMH219";
            _btnSil.Enabled = _seciliNot != null;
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

        private void BicimDegistir(FontStyle stil)
        {
            Font mevcut = _rtbIcerik.SelectionFont ?? _rtbIcerik.Font; // karışık seçimde null gelebilir
            _rtbIcerik.SelectionFont = new Font(mevcut, mevcut.Style ^ stil); // ^ : varsa kaldır, yoksa ekle
            _rtbIcerik.Focus();
            EditorDegisti(); // biçim değişikliği TextChanged tetiklemez
        }

        private void BicimiTemizle()
        {
            _rtbIcerik.SelectionFont = _rtbIcerik.Font;
            _rtbIcerik.Focus();
            EditorDegisti();
        }

        // =====================================================================
        // Yardımcılar
        // =====================================================================

        private void Durum(string metin) => _lblDurum.Text = metin;

        private void SayiyiGuncelle(int? gosterilen = null)
        {
            int toplam = _depo.Sayi;
            int liste = gosterilen ?? _lstNotlar.Items.Count;
            _lblSayi.Text = liste == toplam ? $"{toplam} not" : $"{liste} / {toplam} not gösteriliyor";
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
                }
            }
        }
    }
}
