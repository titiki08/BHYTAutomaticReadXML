using System;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace BhytFileProcessorService.Repositories
{
    public class LogRepository
    {
        private readonly string _connectionString;

        public LogRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        // Đổi thành Async và trả về ID (GUID) của dòng vừa insert
        public async Task<Guid> InsertLogAsync(string fileName, string status)
        {
            using IDbConnection db = new SqlConnection(_connectionString);

            // Dùng OUTPUT INSERTED.Id để lấy lại GUID do SQL Server cấp (NEWID)
            string sql = @"
                INSERT INTO FileProcessingLog (FileName, Status, ReceivedTime) 
                OUTPUT INSERTED.Id
                VALUES (@FileName, @Status, GETDATE())";

            return await db.QuerySingleAsync<Guid>(sql, new { FileName = fileName, Status = status });
        }

        // Update dựa trên ID thay vì FileName để tránh lỗi trùng tên file
        // Thêm tham số newFileName
        public async Task UpdateLogAsync(Guid id, string status, string? error = null, string? newFileName = null)
        {
            using IDbConnection db = new SqlConnection(_connectionString);
            string sql = @"UPDATE FileProcessingLog 
                   SET Status = @Status, ErrorMessage = @Error, ProcessedTime = GETDATE(), FileName = ISNULL(@NewFileName, FileName) 
                   WHERE Id = @Id";
            await db.ExecuteAsync(sql, new { Id = id, Status = status, Error = error, NewFileName = newFileName });
        }
    }
}