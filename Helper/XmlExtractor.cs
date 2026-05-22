using System.Linq;
using System.Xml.Linq;

namespace BhytFileProcessorService.Helpers
{
    public static class XmlExtractor
    {
        public static string ExtractXml1Content(string filePath)
        {
            // Load file XML tổng
            var doc = XDocument.Load(filePath);

            // Tìm thẻ <FILEHOSO> chứa <LOAIHOSO> là "XML1"
            var xml1Node = doc.Descendants("FILEHOSO")
                              .FirstOrDefault(x => (string)x.Element("LOAIHOSO") == "XML1");

            if (xml1Node != null)
            {
                string base64Content = (string)xml1Node.Element("NOIDUNGFILE");

                // Gọi Helper giải mã
                return Base64Decoder.Decode(base64Content);
            }

            throw new System.Exception("Không tìm thấy file XML1 trong hồ sơ.");
        }
    }
}