using BhytFileProcessorService.Repositories;
using BhytFileProcessorService.Models;
using BhytFileProcessorService.Validators;
using BhytFileProcessorService.Services;
using BhytFileProcessorService.Helpers;
using Microsoft.Extensions.Configuration;
using System.Xml.Linq;
using System.Linq;
using System.IO;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace BhytFileProcessorService
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly LogRepository _logRepo;
        private readonly IMasterDataCacheService _masterDataCache;
        private readonly IConfiguration _config;

        private readonly string _folderKiemTra;
        private readonly string _folderHoSoThanhCong;
        private readonly string _folderHoSoLuuLoi;
        private readonly string _folderKiemTraLoi;

        public Worker(ILogger<Worker> logger, LogRepository logRepo, IMasterDataCacheService masterDataCache, IConfiguration config)
        {
            _logger = logger;
            _logRepo = logRepo;
            _masterDataCache = masterDataCache;
            _config = config;

            _folderKiemTra = _config["FilePaths:KiemTra"] ?? @"C:\BHYT\kiemtra";
            _folderHoSoThanhCong = _config["FilePaths:HoSoThanhCong"] ?? @"C:\BHYT\hosothanhcong";
            _folderHoSoLuuLoi = _config["FilePaths:HoSoLuuLoi"] ?? @"C:\BHYT\hosoluuloi";
            _folderKiemTraLoi = _config["FilePaths:KiemTraLoi"] ?? @"C:\BHYT\kiemtraloi";

            Directory.CreateDirectory(_folderKiemTra);
            Directory.CreateDirectory(_folderHoSoThanhCong);
            Directory.CreateDirectory(_folderHoSoLuuLoi);
            Directory.CreateDirectory(_folderKiemTraLoi);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var watcher = new FileSystemWatcher(_folderKiemTra);
            watcher.Filter = "*.XML";
            watcher.Created += OnFileCreated;
            watcher.EnableRaisingEvents = true;

            _logger.LogInformation($"Hệ thống bắt đầu theo dõi thư mục: {_folderKiemTra}");

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }
        }

        private async void OnFileCreated(object sender, FileSystemEventArgs e)
        {
            _logger.LogInformation($"[NHẬN FILE] {e.Name}");
            await Task.Delay(1000); // Chờ copy xong

            Guid logId = Guid.Empty;

            try
            {
                logId = await _logRepo.InsertLogAsync(e.Name, "Pending");

                // ==========================================
                // TRÍCH XUẤT & PARSE XML
                // ==========================================
                string xml1RawContent = XmlExtractor.ExtractXml1Content(e.FullPath);
                var docXml1 = XDocument.Parse(xml1RawContent);
                var thongHopNode = docXml1.Element("TONG_HOP");

                if (thongHopNode == null) throw new Exception("File XML1 không chứa thẻ gốc <TONG_HOP>.");

                var thongTinBang1 = new ThongTinBang1
                {
                    MA_LK = (string?)thongHopNode.Element("MA_LK"),
                    STT = (int?)thongHopNode.Element("STT"),
                    MA_BN = (string?)thongHopNode.Element("MA_BN"),
                    HO_TEN = (string?)thongHopNode.Element("HO_TEN"),
                    SO_CCCD = (string?)thongHopNode.Element("SO_CCCD"),
                    GIOI_TINH = (int?)thongHopNode.Element("GIOI_TINH"),
                    MATINH_CU_TRU = (string?)thongHopNode.Element("MATINH_CU_TRU"),
                    MAHUYEN_CU_TRU = (string?)thongHopNode.Element("MAHUYEN_CU_TRU")
                };

                // ==========================================
                // GỌI VALIDATOR ĐỂ KIỂM TRA LUẬT
                // ==========================================
                var validator = new Bang1Validator(_masterDataCache);
                var validationResult = validator.Validate(thongTinBang1);

                if (!validationResult.IsValid)
                {
                    // Lấy chi tiết lỗi (Tên trường bị lỗi + Lý do)
                    var errorMessages = validationResult.Errors.Select(x => $"{x.PropertyName}-{x.ErrorMessage}");
                    string fullError = string.Join("_", errorMessages);

                    _logger.LogWarning($"[LỖI DỮ LIỆU] File {e.Name} sai luật: {fullError}");
                    await _logRepo.UpdateLogAsync(logId, "Error", fullError);

                    // XỬ LÝ LƯU LỖI CHI TIẾT VÀO TÊN FILE
                    string lyDoLoiSafe = TaoChuoiAnToanChoTenFile(fullError);
                    string tenFileLuuLoi = TaoTenFileMoi(e.Name, $"luuloi_{lyDoLoiSafe}");

                    File.Move(e.FullPath, Path.Combine(_folderHoSoLuuLoi, tenFileLuuLoi), true);
                    return;
                }

                // ==========================================
                // TRƯỜNG HỢP THÀNH CÔNG (GIỮ NGUYÊN TÊN)
                // ==========================================
                await _logRepo.UpdateLogAsync(logId, "Success");

                File.Move(e.FullPath, Path.Combine(_folderHoSoThanhCong, e.Name!), true); // e.Name là tên gốc ban đầu
                _logger.LogInformation($"[XONG] Đã duyệt và chuyển {e.Name} sang HoSoThanhCong (Giữ nguyên tên)");
            }
            catch (Exception ex)
            {
                _logger.LogError($"[LỖI HỆ THỐNG] {e.Name} thất bại: {ex.Message}");

                if (logId != Guid.Empty)
                {
                    await _logRepo.UpdateLogAsync(logId, "SystemError", ex.Message);
                }

                // Exception thường bao gồm luôn cả lỗi ở dòng nào (Line X, Position Y) nếu XML bị gãy
                string lyDoLoiSafe = TaoChuoiAnToanChoTenFile(ex.Message);
                string tenFileKiemTraLoi = TaoTenFileMoi(e.Name, $"kiemtraloi_{lyDoLoiSafe}");

                File.Move(e.FullPath, Path.Combine(_folderKiemTraLoi, tenFileKiemTraLoi), true);
            }
        }

        // ==========================================
        // CÁC HÀM TIỆN ÍCH HỖ TRỢ XỬ LÝ TÊN FILE
        // ==========================================

        private string TaoTenFileMoi(string tenFileGoc, string chuoiTrangThai)
        {
            string tenKhongDuoi = Path.GetFileNameWithoutExtension(tenFileGoc);
            string duoiFile = Path.GetExtension(tenFileGoc);

            string[] cacPhan = tenKhongDuoi.Split('_');

            if (cacPhan.Length >= 3)
            {
                string phanDau = $"{cacPhan[0]}_{cacPhan[1]}";
                string phanSau = string.Join("_", cacPhan.Skip(2));

                return $"{phanDau}_{chuoiTrangThai}_{phanSau}{duoiFile}";
            }
            else
            {
                return $"{tenKhongDuoi}_{chuoiTrangThai}{duoiFile}";
            }
        }

        /// <summary>
        /// Dọn dẹp chuỗi lỗi: Loại bỏ ký tự cấm, thay khoảng trắng thành _, và giới hạn độ dài
        /// </summary>
        private string TaoChuoiAnToanChoTenFile(string rawError)
        {
            if (string.IsNullOrWhiteSpace(rawError)) return "LoiKhongXacDinh";

            // 1. Loại bỏ dấu tiếng Việt để tên file ổn định hơn trên mọi HDH (Tùy chọn)
            string cleanError = RemoveVietnameseTone(rawError);

            // 2. Lấy danh sách các ký tự Windows cấm làm tên file
            char[] invalidChars = Path.GetInvalidFileNameChars();

            // 3. Thay thế ký tự cấm, khoảng trắng, và các dấu dễ gây rối mắt bằng gạch dưới '_'
            string safeStr = new string(cleanError.Select(c => invalidChars.Contains(c) ? '_' : c).ToArray());
            safeStr = safeStr.Replace(" ", "_").Replace(":", "").Replace("|", "_").Replace(".", "_");

            // 4. Xóa các dấu '_' liền kề nhau để tên file khỏi bị dài lê thê (VD: lỗi___o__dong -> loi_o_dong)
            safeStr = Regex.Replace(safeStr, @"_+", "_");

            // 5. Cắt ngắn chuỗi: Tối đa 80 ký tự để chừa độ dài cho Tên File Gốc, tránh lỗi PathTooLongException
            if (safeStr.Length > 80)
            {
                safeStr = safeStr.Substring(0, 80);
            }

            // Xóa dấu '_' bị thừa ở cuối chuỗi (nếu có)
            return safeStr.TrimEnd('_');
        }

        /// <summary>
        /// Hàm hỗ trợ xóa dấu Tiếng Việt
        /// </summary>
        private string RemoveVietnameseTone(string text)
        {
            string result = text.ToLower();
            result = Regex.Replace(result, "à|á|ạ|ả|ã|â|ầ|ấ|ậ|ẩ|ẫ|ă|ằ|ắ|ặ|ẳ|ẵ", "a");
            result = Regex.Replace(result, "è|é|ẹ|ẻ|ẽ|ê|ề|ế|ệ|ể|ễ", "e");
            result = Regex.Replace(result, "ì|í|ị|ỉ|ĩ", "i");
            result = Regex.Replace(result, "ò|ó|ọ|ỏ|õ|ô|ồ|ố|ộ|ổ|ỗ|ơ|ờ|ớ|ợ|ở|ỡ", "o");
            result = Regex.Replace(result, "ù|ú|ụ|ủ|ũ|ư|ừ|ứ|ự|ử|ữ", "u");
            result = Regex.Replace(result, "ỳ|ý|ỵ|ỷ|ỹ", "y");
            result = Regex.Replace(result, "đ", "d");
            return result;
        }
    }
}