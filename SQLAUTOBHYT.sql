CREATE DATABASE BHYT_Integration;
GO
USE BHYT_Integration;
GO
-- Bảng quản lý vòng đời của file
CREATE TABLE FileProcessingLog (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    FileName NVARCHAR(255) NOT NULL,
    MaHoSo NVARCHAR(50), -- Chứa chuỗi TN, NT...
    LoaiHoSo NVARCHAR(50), -- NgoaiTru, NoiTru...
    Status VARCHAR(20) NOT NULL, -- Pending, Success, Error, SystemError
    ErrorMessage NVARCHAR(MAX),
    ReceivedTime DATETIME DEFAULT GETDATE(),
    ProcessedTime DATETIME NULL
);
-- 1. Bảng Danh mục Tỉnh (Dữ liệu cấu hình)
IF OBJECT_ID('DanhMucHuyen', 'U') IS NOT NULL DROP TABLE DanhMucHuyen;
IF OBJECT_ID('DanhMucTinh', 'U') IS NOT NULL DROP TABLE DanhMucTinh;

CREATE TABLE DanhMucTinh (
    MaTinh VARCHAR(3) PRIMARY KEY,
    TenTinh NVARCHAR(100) NOT NULL
);

-- 2. Bảng Danh mục Huyện
CREATE TABLE DanhMucHuyen (
    MaHuyen VARCHAR(3) PRIMARY KEY,
    MaTinh VARCHAR(3) FOREIGN KEY REFERENCES DanhMucTinh(MaTinh),
    TenHuyen NVARCHAR(100) NOT NULL
);

-- 3. Bảng quản lý Log (Cập nhật thêm Index để truy vấn file nhanh hơn)
IF OBJECT_ID('FileProcessingLog', 'U') IS NOT NULL DROP TABLE FileProcessingLog;

CREATE TABLE FileProcessingLog (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    FileName NVARCHAR(500) NOT NULL, -- Tăng độ dài để chứa cả tên lỗi
    MaHoSo NVARCHAR(50), 
    LoaiHoSo NVARCHAR(50), 
    Status VARCHAR(20) NOT NULL, 
    ErrorMessage NVARCHAR(MAX),
    ReceivedTime DATETIME DEFAULT GETDATE(),
    ProcessedTime DATETIME NULL
);

-- Tạo Index trên FileName để tra cứu nhanh khi có hàng ngàn file
CREATE INDEX IX_FileProcessingLog_FileName ON FileProcessingLog(FileName);
GO

-- 4. Insert Danh mục Tỉnh (Danh sách đã chuẩn hóa theo yêu cầu của bạn)
INSERT INTO DanhMucTinh (MaTinh, TenTinh) VALUES 
('01', N'Hà Nội'), ('04', N'Cao Bằng'), ('08', N'Tuyên Quang'), ('11', N'Điện Biên'),
('12', N'Lai Châu'), ('14', N'Sơn La'), ('15', N'Lào Cai'), ('19', N'Thái Nguyên'),
('20', N'Lạng Sơn'), ('22', N'Quảng Ninh'), ('24', N'Bắc Ninh'), ('25', N'Phú Thọ'),
('31', N'Hải Phòng'), ('33', N'Hưng Yên'), ('35', N'Ninh Bình'), ('38', N'Thanh Hóa'),
('40', N'Nghệ An'), ('42', N'Hà Tĩnh'), ('44', N'Quảng Trị'), ('46', N'Huế'),
('48', N'Đà Nẵng'), ('51', N'Quảng Ngãi'), ('52', N'Gia Lai'), ('56', N'Khánh Hòa'),
('66', N'Đắk Lắk'), ('68', N'Lâm Đồng'), ('75', N'Đồng Nai'), ('79', N'Hồ Chí Minh'),
('80', N'Tây Ninh'), ('87', N'Đồng Tháp'), ('89', N'Vĩnh Long'), ('91', N'An Giang'),
('92', N'Cần Thơ'), ('96', N'Cà Mau');
GO