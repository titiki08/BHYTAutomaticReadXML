using System;
using System.Text;

namespace BhytFileProcessorService.Helpers
{
	public static class Base64Decoder
	{
		public static string Decode(string base64String)
		{
			if (string.IsNullOrWhiteSpace(base64String))
				return string.Empty;

			try
			{
				// Giải mã Base64 thành mảng byte
				byte[] data = Convert.FromBase64String(base64String);

				// Chuyển mảng byte thành chuỗi UTF-8
				string decodedString = Encoding.UTF8.GetString(data);

				// Cắt bỏ ký tự BOM (Ví dụ: 77u/ trong Base64 sẽ sinh ra ký tự rác trước <?xml)
				int xmlStartIndex = decodedString.IndexOf("<?xml", StringComparison.OrdinalIgnoreCase);
				if (xmlStartIndex > 0)
				{
					decodedString = decodedString.Substring(xmlStartIndex);
				}

				return decodedString;
			}
			catch (Exception ex)
			{
				throw new Exception($"Lỗi giải mã Base64: {ex.Message}");
			}
		}
	}
}