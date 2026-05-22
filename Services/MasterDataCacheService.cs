using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.SqlClient;
using Dapper;
using Microsoft.Extensions.Configuration;
using System;

namespace BhytFileProcessorService.Services
{
    public class MasterDataCacheService : IMasterDataCacheService
    {
        // Sử dụng HashSet để tra cứu cực nhanh (O(1))
        private readonly HashSet<string> _danhSachTinh = new();
        private readonly Dictionary<string, HashSet<string>> _danhSachHuyen = new();

        public MasterDataCacheService(IConfiguration config)
        {
            string connectionString = config.GetConnectionString("DefaultConnection") ?? "";
            LoadDataFromDatabase(connectionString);
        }

        private void LoadDataFromDatabase(string connectionString)
        {
            try
            {
                using var db = new SqlConnection(connectionString);

                // 1. Tải danh sách Tỉnh từ SQL
                var dsTinh = db.Query<string>("SELECT MaTinh FROM DanhMucTinh").ToList();
                foreach (var tinh in dsTinh)
                {
                    _danhSachTinh.Add(tinh.Trim());
                }

                // 2. Tải danh sách Huyện từ SQL
                var dsHuyen = db.Query("SELECT MaTinh, MaHuyen FROM DanhMucHuyen").ToList();
                foreach (var huyen in dsHuyen)
                {
                    string maTinh = huyen.MaTinh.Trim();
                    string maHuyen = huyen.MaHuyen.Trim();

                    if (!_danhSachHuyen.ContainsKey(maTinh))
                    {
                        _danhSachHuyen[maTinh] = new HashSet<string>();
                    }
                    _danhSachHuyen[maTinh].Add(maHuyen);
                }

                Console.WriteLine($"[CACHE] Đã nạp thành công {_danhSachTinh.Count} tỉnh từ SQL Server.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LỖI CACHE] Không thể kết nối SQL: {ex.Message}");
            }
        }

        public bool IsMaTinhHopLe(string maTinh)
        {
            if (string.IsNullOrWhiteSpace(maTinh)) return false;
            return _danhSachTinh.Contains(maTinh.Trim());
        }

        public bool IsMaHuyenHopLe(string maTinh, string maHuyen)
        {
            if (string.IsNullOrWhiteSpace(maTinh) || string.IsNullOrWhiteSpace(maHuyen)) return false;

            maTinh = maTinh.Trim();
            maHuyen = maHuyen.Trim();

            if (_danhSachHuyen.TryGetValue(maTinh, out var danhSachHuyenCuaTinh))
            {
                return danhSachHuyenCuaTinh.Contains(maHuyen);
            }
            return false;
        }
    }
}