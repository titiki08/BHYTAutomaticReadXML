using FluentValidation;
using BhytFileProcessorService.Models;
using BhytFileProcessorService.Services;
using System.Text.RegularExpressions;

namespace BhytFileProcessorService.Validators
{
	public class Bang1Validator : AbstractValidator<ThongTinBang1>
	{
		private readonly IMasterDataCacheService _masterDataCache;

		// Tiêm (Inject) Cache Service vào Validator
		public Bang1Validator(IMasterDataCacheService masterDataCache)
		{
			_masterDataCache = masterDataCache;

			// Đặt mức xả lỗi: Dừng lại ngay ở lỗi đầu tiên của mỗi trường, không check tiếp các luật thừa
			ClassLevelCascadeMode = CascadeMode.Stop;

			// 1. & 2. & 3. & 4. NHÓM THÔNG TIN HÀNH CHÍNH CƠ BẢN
			RuleFor(x => x.MA_LK)
				.NotEmpty().WithMessage("Mã liên kết (MA_LK) không được để trống.");

			RuleFor(x => x.STT)
				.GreaterThan(0).WithMessage("Số thứ tự (STT) phải lớn hơn 0.");

			RuleFor(x => x.MA_BN)
				.NotEmpty().WithMessage("Mã bệnh nhân (MA_BN) không được để trống.");

			RuleFor(x => x.HO_TEN)
				.NotEmpty().WithMessage("Họ tên (HO_TEN) không được để trống.");


			// 5. LUẬT SO_CCCD (Cho phép rỗng với sơ sinh/cấp cứu, nếu có thì phải chuẩn)
			RuleFor(x => x.SO_CCCD)
				.Must(BeAValidIdentityNumber!)
				// Lệnh When: Chỉ chạy block kiểm tra này NẾU SO_CCCD có dữ liệu
				.When(x => !string.IsNullOrWhiteSpace(x.SO_CCCD))
				.WithMessage("SO_CCCD không hợp lệ. Phải là 12 số định danh hoặc đúng chuẩn Hộ chiếu.");


			// 7. LUẬT GIOI_TINH (Bắt buộc 1: Nam, 2: Nữ, 3: Chưa XĐ)
			RuleFor(x => x.GIOI_TINH)
				.NotNull().WithMessage("Giới tính (GIOI_TINH) không được để trống.")
				.Must(g => g == 1 || g == 2 || g == 3)
				.WithMessage("Giới tính (GIOI_TINH) sai quy định. Chỉ chấp nhận: 1 (Nam), 2 (Nữ), 3 (Chưa xác định).");


			// 13. LUẬT MATINH_CU_TRU
			RuleFor(x => x.MATINH_CU_TRU)
				.NotEmpty().WithMessage("Mã tỉnh cư trú (MATINH_CU_TRU) không được để trống.")
				.MaximumLength(3).WithMessage("Mã tỉnh cư trú tối đa 3 ký tự.")
				.Must(maTinh => _masterDataCache.IsMaTinhHopLe(maTinh!))
				.WithMessage(x => $"Mã tỉnh '{x.MATINH_CU_TRU}' không tồn tại trong danh mục TT 07/2016/TT-BCA.");


			// 14. LUẬT MAHUYEN_CU_TRU (Kiểm tra chéo với MATINH_CU_TRU)
			RuleFor(x => x.MAHUYEN_CU_TRU)
				.NotEmpty().WithMessage("Mã huyện cư trú (MAHUYEN_CU_TRU) không được để trống.")
				.MaximumLength(3).WithMessage("Mã huyện cư trú tối đa 3 ký tự.")
				.Must((model, maHuyen) => _masterDataCache.IsMaHuyenHopLe(model.MATINH_CU_TRU, maHuyen!))
				.WithMessage(x => $"Mã huyện '{x.MAHUYEN_CU_TRU}' không hợp lệ hoặc không trực thuộc tỉnh '{x.MATINH_CU_TRU}'.");
		}

		// --- Các hàm Validate tùy chỉnh bổ trợ ---

		/// <summary>
		/// Kiểm tra định dạng CCCD (12 số) hoặc Hộ chiếu (Chữ + số)
		/// </summary>
		private bool BeAValidIdentityNumber(string cccd)
		{
			cccd = cccd.Trim();

			// Nếu là số hoàn toàn, kiểm tra xem có đúng 12 số (CCCD/Định danh) hoặc 9 số (CMND cũ) không
			if (cccd.All(char.IsDigit))
			{
				return cccd.Length == 12 || cccd.Length == 9;
			}

			// Nếu có chữ cái (Hộ chiếu), thường độ dài từ 7 đến 9 ký tự (Ví dụ: B1234567)
			// Regex cơ bản cho hộ chiếu: Bắt đầu bằng 1 kí tự chữ, theo sau là dãy số
			var passportRegex = new Regex(@"^[A-Za-z][0-9]{6,9}$");
			return passportRegex.IsMatch(cccd);
		}
	}
}