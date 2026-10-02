# 🏥 School Management System — Health Service

> Student Health Metrics Management Microservice

Quản lý chỉ số sức khỏe của học sinh (cân nặng, chiều cao, vòng đầu, vòng ngực) và phân loại BMI theo chuẩn WHO.

---

## 🐋 Docker

```bash
docker pull arseneherlock/schoolmanagementsystem-healthservice-api:latest
```

```bash
docker run -d -p 5070:8080 \
  -e "ConnectionStrings__DefaultConnection=Host=ep-silent-grass-ax8p3v6b-pooler.c-4.us-east-2.aws.neon.tech;Port=5432;Database=kindergartenDB;Username=neondb_owner;Password=npg_TJUcOZ7nyg9z;SslMode=Require;TrustServerCertificate=true" \
  -e "Jwt__Key=SchoolManagementSystem-Jwt-Key-2026-Strong!" \
  -e "Jwt__Issuer=SchoolManagementSystem.AuthService" \
  -e "Jwt__Audience=SchoolManagementSystem" \
  --name health-service \
  arseneherlock/schoolmanagementsystem-healthservice-api:latest
```

---

## 📋 APIs

| # | Method | Endpoint | Auth | Description |
|---|--------|----------|------|-------------|
| 1 | `POST` | `/api/suckhoe` | ADMIN | **[C]** Nhập chỉ số 1 học sinh (upsert theo ngày) |
| 2 | `POST` | `/api/suckhoe/hang-loat` | ADMIN | **[C]** Nhập hàng loạt cho cả lớp |
| 3 | `GET` | `/api/suckhoe/{id}` | — | **[R]** Lấy 1 bản ghi theo Id |
| 4 | `GET` | `/api/suckhoe/lich-su/{hocSinhId}?nam=2026` | — | **[R]** Lịch sử chỉ số của 1 học sinh |
| 5 | `POST` | `/api/suckhoe/ca-lop` | — | **[R]** Chỉ số cả lớp trong 1 ngày |
| 6 | `POST` | `/api/suckhoe/bmi` | — | **[R]** Phân loại BMI chuẩn WHO cho cả lớp |
| 7 | `PUT` | `/api/suckhoe/{id}` | ADMIN | **[U]** Cập nhật chỉ số 1 bản ghi theo Id |
| 8 | `DELETE` | `/api/suckhoe/{id}` | ADMIN | **[D]** Xóa 1 bản ghi theo Id |

---

## 📊 Bảng phân loại BMI (WHO)

| Phân loại | BMI (kg/m²) |
|-----------|-------------|
| Cân nặng thấp (gầy) | < 18.5 |
| Bình thường | 18.5 – 24.9 |
| Tiền béo phì (Thừa cân) | 25.0 – 29.9 |
| Béo phì độ I | 30.0 – 34.9 |
| Béo phì độ II | 35.0 – 39.9 |
| Béo phì độ III | ≥ 40 |
