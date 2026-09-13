# 🏫 School Management System — News Service

> News, Announcements & Articles Microservice

The News Service handles the creation, updating, retrieval, and deletion of news articles and school announcements for the School Management System.

---

## 🐋 Docker

> **Lưu ý:** Chức năng này sẽ được chạy bằng container từ Docker. Do đó, người sau chỉ cần pull image về chạy, không cần tải source code về máy trừ khi cần chỉnh sửa hoặc phát triển thêm tính năng.

### 📥 Pull Image

```bash
docker pull arseneherlock/schoolmanagementsystem-newsservice-api:latest
```

### ▶️ Run Service

```bash
docker run -d -p 5100:8080 \
  -e "ConnectionStrings__NewsDb=Host=ep-silent-grass-ax8p3v6b-pooler.c-4.us-east-2.aws.neon.tech;Port=5432;Database=kindergartenDB;Username=neondb_owner;Password=npg_TJUcOZ7nyg9z;SslMode=Require;TrustServerCertificate=true" \
  -e "Jwt__Key=SchoolManagementSystem-Jwt-Key-2026-Strong!" \
  -e "Jwt__Issuer=SchoolManagementSystem.AuthService" \
  -e "Jwt__Audience=SchoolManagementSystem" \
  --name news-service \
  arseneherlock/schoolmanagementsystem-newsservice-api:latest
```

---

## 📰 APIs

| # | Method | Endpoint | Description |
|---|--------|----------|-------------|
| 1 | `POST` | `/api/news` | Create a new news article (Requires ADMIN/NhanSu) |
| 2 | `GET`  | `/api/news` | Get a paginated list of news articles |
| 3 | `GET`  | `/api/news/{id}` | Get details of a specific news article |
| 4 | `PUT`  | `/api/news/{id}` | Update an existing news article (Requires ADMIN/NhanSu) |
| 5 | `DELETE`| `/api/news/{id}` | Soft delete a news article (Requires ADMIN) |
