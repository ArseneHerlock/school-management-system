# 🏥 School Management System — Health Service

> Student Health Metrics Management Microservice

Quản lý chỉ số sức khỏe của học sinh (cân nặng, chiều cao, vòng đầu, vòng ngực) và phân nhóm FCM.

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
| 3 | `GET` | `/api/suckhoe/lich-su/{hocSinhId}?nam=2026` | Public | Lịch sử chỉ số của 1 học sinh |
| 4 | `POST` | `/api/suckhoe/ca-lop` | Public | Chỉ số cả lớp trong 1 ngày |
| 5 | `POST` | `/api/suckhoe/phan-nhom-fcm` | Public | Phân nhóm FCM theo cân nặng |
