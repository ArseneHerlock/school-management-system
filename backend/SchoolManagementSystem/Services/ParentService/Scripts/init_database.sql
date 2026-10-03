-- ==============================================================================
-- KHOI TAO CO SO DU LIEU POSTGRESQL (NEON DB: kindergartenDB)
-- DICH VU: StudentService - School Management System
-- ==============================================================================

-- 1. Tao bang HocSinh
CREATE TABLE IF NOT EXISTS "HocSinh" (
    "Id" VARCHAR(50) PRIMARY KEY,
    "TenHocSinh" VARCHAR(150) NOT NULL,
    "NgaySinh" TIMESTAMP WITH TIME ZONE NOT NULL,
    "GioiTinh" VARCHAR(20) NOT NULL,
    "DiaChi" VARCHAR(250) NOT NULL,
    "LopId" VARCHAR(50) NULL,
    "TrangThaiHoc" VARCHAR(50) NOT NULL DEFAULT 'Đang học',
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE NULL
);

-- 2. Tao bang PhuHuynh
CREATE TABLE IF NOT EXISTS "PhuHuynh" (
    "Id" VARCHAR(50) PRIMARY KEY,
    "HoTen" VARCHAR(150) NOT NULL,
    "SoDienThoai" VARCHAR(20) NOT NULL,
    "Email" VARCHAR(150) NULL,
    "DiaChi" VARCHAR(500) NULL,
    "MoiQuanHe" VARCHAR(50) NULL,
    "NgheNghiep" VARCHAR(150) NULL,
    "NoiLamViec" VARCHAR(250) NULL,
    "CCCD" VARCHAR(20) NULL,
    "NgaySinh" TIMESTAMP WITH TIME ZONE NULL,
    "GioiTinh" VARCHAR(10) NULL,
    "TaiKhoanId" VARCHAR(50) NULL,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP WITH TIME ZONE NULL
);

-- 3. Tao bang lien ket PhuHuynh_HocSinh (Quan he n - n)
CREATE TABLE IF NOT EXISTS "PhuHuynh_HocSinh" (
    "Id" VARCHAR(50) PRIMARY KEY,
    "PhuHuynhId" VARCHAR(50) NOT NULL,
    "HocSinhId" VARCHAR(50) NOT NULL,
    "QuanHe" VARCHAR(50) NOT NULL DEFAULT 'Người giám hộ',
    "LaLienHeChinh" BOOLEAN NOT NULL DEFAULT FALSE,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT "FK_PhuHuynh_HocSinh_PhuHuynh" FOREIGN KEY ("PhuHuynhId") REFERENCES "PhuHuynh"("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_PhuHuynh_HocSinh_HocSinh" FOREIGN KEY ("HocSinhId") REFERENCES "HocSinh"("Id") ON DELETE CASCADE,
    CONSTRAINT "UQ_PhuHuynh_HocSinh" UNIQUE ("HocSinhId", "PhuHuynhId")
);

-- Chi muc tim kiem
CREATE INDEX IF NOT EXISTS "IX_HocSinh_TenHocSinh" ON "HocSinh"("TenHocSinh");
CREATE INDEX IF NOT EXISTS "IX_HocSinh_LopId" ON "HocSinh"("LopId");
CREATE INDEX IF NOT EXISTS "IX_PhuHuynh_SoDienThoai" ON "PhuHuynh"("SoDienThoai");
CREATE INDEX IF NOT EXISTS "IX_PhuHuynh_HocSinh_HocSinhId" ON "PhuHuynh_HocSinh"("HocSinhId");
CREATE INDEX IF NOT EXISTS "IX_PhuHuynh_HocSinh_PhuHuynhId" ON "PhuHuynh_HocSinh"("PhuHuynhId");

-- Du lieu mau khoi tao (Seed Data)
INSERT INTO "HocSinh" ("Id", "TenHocSinh", "NgaySinh", "GioiTinh", "DiaChi", "LopId", "TrangThaiHoc", "CreatedAt")
VALUES 
    ('HS001', 'Nguyễn Văn An', '2020-05-15 00:00:00+00', 'Nam', '123 Đường Lê Lợi, Phường 1, Quận 1, TP.HCM', 'LOP_MAM_01', 'Đang học', CURRENT_TIMESTAMP),
    ('HS002', 'Trần Thị Mai', '2020-08-20 00:00:00+00', 'Nữ', '78 Đường Nguyễn Trãi, Phường 2, Quận 5, TP.HCM', 'LOP_MAM_01', 'Đang học', CURRENT_TIMESTAMP)
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO "PhuHuynh" ("Id", "HoTen", "SoDienThoai", "Email", "DiaChi", "MoiQuanHe", "NgheNghiep", "NoiLamViec", "CCCD", "NgaySinh", "GioiTinh", "TaiKhoanId", "CreatedAt")
VALUES 
    ('PH001', 'Nguyễn Văn Bình', '0912345678', 'nguyenvanbinh@gmail.com', '123 Đường Lê Lợi, Phường 1, Quận 1, TP.HCM', 'Bố', 'Kỹ sư phần mềm', 'Công ty Công nghệ ABC', '079085001234', '1988-06-15 00:00:00+00', 'Nam', 'TK_PH_001', CURRENT_TIMESTAMP),
    ('PH002', 'Lê Thị Thảo', '0988776655', 'lethithao@gmail.com', '78 Đường Nguyễn Trãi, Phường 2, Quận 5, TP.HCM', 'Mẹ', 'Giáo viên', 'Trường THCS Lê Quý Đôn', '079190005678', '1990-09-20 00:00:00+00', 'Nữ', 'TK_PH_002', CURRENT_TIMESTAMP)
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO "PhuHuynh_HocSinh" ("Id", "PhuHuynhId", "HocSinhId", "QuanHe", "LaLienHeChinh", "CreatedAt")
VALUES 
    ('LK001', 'PH001', 'HS001', 'Bố', TRUE, CURRENT_TIMESTAMP)
ON CONFLICT ("HocSinhId", "PhuHuynhId") DO NOTHING;
