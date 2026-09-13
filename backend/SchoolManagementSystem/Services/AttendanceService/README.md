# 🏫 School Management System — Attendance Service

> Student Attendance & Statistics Microservice

The Attendance Service handles daily check-in, check-out, and attendance statistics for students in the School Management System.

---

## 🐋 Docker

> **Lưu ý:** Chức năng này sẽ được chạy bằng container từ Docker. Do đó, người sau chỉ cần pull image về chạy, không cần tải source code về máy trừ khi cần chỉnh sửa hoặc phát triển thêm tính năng.

### 📥 Pull Image

```bash
docker pull arseneherlock/schoolmanagementsystem-attendanceservice-api:latest
```

### ▶️ Run Service

```bash
docker run -d -p 5068:8080 \
  -e "ConnectionStrings__DefaultConnection=Host=ep-silent-grass-ax8p3v6b-pooler.c-4.us-east-2.aws.neon.tech;Port=5432;Database=kindergartenDB;Username=neondb_owner;Password=npg_TJUcOZ7nyg9z;SslMode=Require;TrustServerCertificate=true" \
  -e "Jwt__Key=SchoolManagementSystem-Jwt-Key-2026-Strong!" \
  -e "Jwt__Issuer=SchoolManagementSystem.AuthService" \
  -e "Jwt__Audience=SchoolManagementSystem" \
  --name attendance-service \
  arseneherlock/schoolmanagementsystem-attendanceservice-api:latest
```

---

## 📰 APIs

| # | Method | Endpoint | Description |
|---|--------|----------|-------------|
| 1 | POST | /api/diemdanh/den | Check-in a student (Record arrival time) |
| 2 | POST | /api/diemdanh/ve | Check-out a student (Record departure time) |
| 3 | GET  | /api/diemdanh/thongke/{hocSinhId} | Get attendance statistics for a specific month/year |

