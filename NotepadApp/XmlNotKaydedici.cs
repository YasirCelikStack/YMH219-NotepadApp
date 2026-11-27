using System.Xml.Serialization;

namespace NotepadApp
{
    /// <summary>Notları XmlSerializer ile XML biçiminde serileştirir (dışa/içe aktarma için).</summary>
    public class XmlNotKaydedici : NotKaydedici
    {
        private static readonly XmlSerializer Serilestirici = new(typeof(NotDosyasi));

        public override string Uzanti => ".xml";
        public override string DosyaFiltresi => "XML dosyası (*.xml)|*.xml";

        protected override void Yaz(StreamWriter yazici, NotDosyasi dosya)
        {
            Serilestirici.Serialize(yazici, dosya);
        }

        protected override NotDosyasi? Oku(StreamReader okuyucu)
        {
            try
            {
                return Serilestirici.Deserialize(okuyucu) as NotDosyasi;
            }
            catch (InvalidOperationException ex) // XmlSerializer biçim hatalarını bu türle sarar
            {
                throw new NotDosyasiBozukException($"XML biçimi bozuk: {ex.InnerException?.Message ?? ex.Message}", ex);
            }
        }
    }
}
