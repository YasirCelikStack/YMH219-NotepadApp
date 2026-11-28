using System.Text.Json;
using System.Text.Json.Serialization;

namespace NotepadApp
{
    /// <summary>Uygulama ayarları: tema, otomatik kaydetme, sıralama. Notlardan ayrı bir dosyada saklanır.</summary>
    public class Ayarlar
    {
        public bool KoyuTema { get; set; }
        public bool OtomatikKaydet { get; set; } = true;
        public NotSiralama Siralama { get; set; } = NotSiralama.SonDuzenlenen;

        [JsonIgnore] // dosyaya yazılmaz, KoyuTema'dan hesaplanır
        public Tema Tema => KoyuTema ? Tema.KoyuTema : Tema.Acik;
    }

    /// <summary>
    /// Ayarları ayarlar.json dosyasına yazar / okur.
    /// Dosya yoksa veya bozuksa varsayılan ayarlar kullanılır; uygulama çökmez.
    /// </summary>
    public class AyarDeposu
    {
        private static readonly JsonSerializerOptions Secenekler = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly string _yol;

        public AyarDeposu(string yol)
        {
            _yol = yol;
        }

        public Ayarlar Yukle()
        {
            try
            {
                if (!File.Exists(_yol)) return new Ayarlar();
                return JsonSerializer.Deserialize<Ayarlar>(File.ReadAllText(_yol), Secenekler) ?? new Ayarlar();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                return new Ayarlar();
            }
        }

        /// <summary>Ayarları kaydeder. Başarılıysa true döner (başarısızlık uygulamayı durdurmaz).</summary>
        public bool Kaydet(Ayarlar ayarlar)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_yol)!);
                File.WriteAllText(_yol, JsonSerializer.Serialize(ayarlar, Secenekler));
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
