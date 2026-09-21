# 🏫 School Management System — Class Service

> Class Management & Student Enrollment Microservice

The Class Service handles the creation, update, and deletion of classes, as well as managing the list of students enrolled in each class.

---

## 🐋 Docker

> **Lưu ý:** Chức năng này sẽ được chạy bằng container từ Docker. Do đó, người sau chỉ cần pull image về chạy, không cần tải source code về máy trừ khi cần chỉnh sửa hoặc phát triển thêm tính năng.

### 📥 Pull Image

```bash
docker pull arseneherlock/schoolmanagementsystem-classservice-api:latest
```

### ▶️ Run Service

```bash
docker run -d -p 5069:8080 \
  -e "ConnectionStrings__DefaultConnection=Host=ep-silent-grass-ax8p3v6b-pooler.c-4.us-east-2.aws.neon.tech;Port=5432;Database=kindergartenDB;Username=neondb_owner;Password=npg_TJUcOZ7nyg9z;SslMode=Require;TrustServerCertificate=true" \
  -e "Jwt__Key=SchoolManagementSystem-Jwt-Key-2026-Strong!" \
  -e "Jwt__Issuer=SchoolManagementSystem.AuthService" \
  -e "Jwt__Audience=SchoolManagementSystem" \
  --name class-service \
  arseneherlock/schoolmanagementsystem-classservice-api:latest
```

---

## 📰 APIs

| # | Method | Endpoint | Auth | Description |
|---|--------|----------|------|-------------|
| 1 | `GET` | `/api/lop` | Public | Lấy danh sách tất cả các lớp |
| 2 | `GET` | `/api/lop/{id}` | Public | Lấy thông tin chi tiết một lớp |
| 3 | `GET` | `/api/lop/{id}/hoc-sinh` | Public | Lấy danh sách học sinh trong lớp |
| 4 | `POST` | `/api/lop` | ADMIN | Tạo lớp mới |
| 5 | `PUT` | `/api/lop/{id}` | ADMIN | Cập nhật thông tin lớp |
| 6 | `DELETE` | `/api/lop/{id}` | ADMIN | Xóa lớp |
| 7 | `POST` | `/api/lop/{id}/hoc-sinh` | ADMIN | Thêm học sinh vào lớp |
