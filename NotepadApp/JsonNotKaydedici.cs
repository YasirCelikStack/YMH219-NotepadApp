using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NotepadApp
{
    /// <summary>Notları System.Text.Json ile JSON biçiminde serileştirir.</summary>
    public class JsonNotKaydedici : NotKaydedici
    {
        private static readonly JsonSerializerOptions Secenekler = new()
        {
            WriteIndented = true,                                   // insan tarafından okunabilir, girintili JSON
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,  // Türkçe karakterler ş yerine ş olarak yazılsın
            Converters = { new JsonStringEnumConverter() }          // renkler 3 yerine "Sari" gibi okunur yazılsın
        };

        public override string Uzanti => ".json";
        public override string DosyaFiltresi => "JSON dosyası (*.json)|*.json";

        protected override void Yaz(StreamWriter yazici, NotDosyasi dosya)
        {
            string json = JsonSerializer.Serialize(dosya, Secenekler);
            yazici.Write(json);
        }

        protected override NotDosyasi? Oku(StreamReader okuyucu)
        {
            string json = okuyucu.ReadToEnd();
            try
            {
                return JsonSerializer.Deserialize<NotDosyasi>(json, Secenekler);
            }
            catch (JsonException ex)
            {
                throw new NotDosyasiBozukException($"JSON biçimi bozuk: {ex.Message}", ex);
            }
        }
    }
}
