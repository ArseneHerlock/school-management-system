-- ==============================================================================
-- CAP NHAT MODEL PHU HUYNH (PARENT MODEL) TRONG CO SO DU LIEU POSTGRESQL (NEON DB)
-- DICH VU: ParentService - School Management System
-- ==============================================================================

-- 1. Bo sung cac cot thong tin chi tiet cho bang PhuHuynh
ALTER TABLE "PhuHuynh"
    ADD COLUMN IF NOT EXISTS "Email" VARCHAR(150) NULL,
    ADD COLUMN IF NOT EXISTS "DiaChi" VARCHAR(500) NULL,
    ADD COLUMN IF NOT EXISTS "MoiQuanHe" VARCHAR(50) NULL,
    ADD COLUMN IF NOT EXISTS "NgheNghiep" VARCHAR(150) NULL,
    ADD COLUMN IF NOT EXISTS "NoiLamViec" VARCHAR(250) NULL,
    ADD COLUMN IF NOT EXISTS "CCCD" VARCHAR(20) NULL,
    ADD COLUMN IF NOT EXISTS "NgaySinh" TIMESTAMP WITH TIME ZONE NULL,
    ADD COLUMN IF NOT EXISTS "GioiTinh" VARCHAR(10) NULL;

-- 2. Cap nhat du lieu mau cho Phu Huynh da co (PH001)
UPDATE "PhuHuynh"
SET 
    "DiaChi" = '123 Đường Lê Lợi, Phường 1, Quận 1, TP.HCM',
    "MoiQuanHe" = 'Bố',
    "NgheNghiep" = 'Kỹ sư phần mềm',
    "NoiLamViec" = 'Công ty Công nghệ ABC',
    "Email" = 'nguyenvanbinh@gmail.com',
    "CCCD" = '079085001234',
    "GioiTinh" = 'Nam',
    "NgaySinh" = '1988-06-15 00:00:00+00'
WHERE "Id" = 'PH001';

-- 3. Cap nhat du lieu mau cho PH010 (neu ton tai)
UPDATE "PhuHuynh"
SET 
    "DiaChi" = '456 Đường Nguyễn Huệ, Phường Bến Nghé, Quận 1, TP.HCM',
    "MoiQuanHe" = 'Bố',
    "NgheNghiep" = 'Kinh doanh tự do',
    "NoiLamViec" = 'Cửa hàng Bách Hóa Xanh',
    "Email" = 'binh.nguyen@example.com',
    "CCCD" = '079085005678',
    "GioiTinh" = 'Nam',
    "NgaySinh" = '1986-10-20 00:00:00+00'
WHERE "Id" = 'PH010';
