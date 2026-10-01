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
| 1 | `POST` | `/api/suckhoe` | ADMIN | Nhập chỉ số 1 học sinh (upsert theo ngày) |
| 2 | `POST` | `/api/suckhoe/hang-loat` | ADMIN | Nhập hàng loạt cho cả lớp |
| 3 | `GET` | `/api/suckhoe/lich-su/{hocSinhId}?nam=2026` | — | Lịch sử chỉ số của 1 học sinh |
| 4 | `POST` | `/api/suckhoe/ca-lop` | — | Chỉ số cả lớp trong 1 ngày |
| 5 | `POST` | `/api/suckhoe/bmi` | — | Phân loại BMI chuẩn WHO cho cả lớp |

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
