# 🏫 School Management System — Media Service

> File Storage & Media Management Microservice

The Media Service handles the uploading, serving, and deletion of media files, images, and documents for the School Management System.

---

## 🐋 Docker

> **Lưu ý:** Chức năng này sẽ được chạy bằng container từ Docker. Do đó, người sau chỉ cần pull image về chạy, không cần tải source code về máy trừ khi cần chỉnh sửa hoặc phát triển thêm tính năng.

### 📥 Pull Image

```bash
docker pull arseneherlock/schoolmanagementsystem-mediaservice-api:latest
```

### ▶️ Run Service

```bash
docker run -d -p 5200:8080 \
  -e "ConnectionStrings__MediaDb=Host=ep-silent-grass-ax8p3v6b-pooler.c-4.us-east-2.aws.neon.tech;Port=5432;Database=kindergartenDB;Username=neondb_owner;Password=npg_TJUcOZ7nyg9z;SslMode=Require;TrustServerCertificate=true" \
  -e "Jwt__Key=SchoolManagementSystem-Jwt-Key-2026-Strong!" \
  -e "Jwt__Issuer=SchoolManagementSystem.AuthService" \
  -e "Jwt__Audience=SchoolManagementSystem" \
  -v media_uploads:/app/uploads \
  --name media-service \
  arseneherlock/schoolmanagementsystem-mediaservice-api:latest
```
*(Lưu ý: Volume `media_uploads` được sử dụng để dữ liệu file không bị mất khi container khởi động lại).*

---

## 📰 APIs

| # | Method | Endpoint | Description |
|---|--------|----------|-------------|
| 1 | `POST` | `/api/media/upload` | Upload a new file (Requires authentication) |
| 2 | `GET`  | `/api/media/{id}` | Get metadata and URL for a specific file |
| 3 | `DELETE`| `/api/media/{id}` | Permanently delete a file (Requires ADMIN) |
