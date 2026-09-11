# 🏫 School Management System — Auth Service

> Authentication & Account Management Microservice

The Auth Service handles user authentication, authorization, and account management for the School Management System.

---

## 🐳 Docker

### 📥 Pull Image

```bash
docker pull arseneherlock/schoolmanagementsystem-authservice-api:latest
```
▶️ Run Service
```
docker run -d -p 8081:8080 `
  -e "ConnectionStrings__AuthDb=Host=ep-silent-grass-ax8p3v6b-pooler.c-4.us-east-2.aws.neon.tech;Port=5432;Database=kindergartenDB;Username=neondb_owner;Password=npg_TJUcOZ7nyg9z;SSL Mode=Require;Channel Binding=Require" `
  -e "Jwt__Key=SchoolManagementSystem-Jwt-Key-2026-Strong!" `
  -e "Jwt__Issuer=SchoolManagementSystem.AuthService" `
  -e "Jwt__Audience=SchoolManagementSystem" `
  -e "Admin__UserName=admin" `
  -e "Admin__Email=admin@school.local" `
  -e "Admin__Password=Admin123!" `
  --name auth-service `
  arseneherlock/schoolmanagementsystem-authservice-api:latest
```
## 🔐 APIs

| # | Method | Endpoint | Description |
|---|--------|----------|-------------|
| 1 | `POST` | `/api/Auth/login` | Log in to the system |
| 2 | `POST` | `/api/Auth/users` | Create a new user account |
| 3 | `POST` | `/api/Auth/change-initial-password` | Change the initial password |
| 4 | `PUT` | `/api/Auth/users/{userId}/password` | Change user password |
| 5 | `PUT` | `/api/Auth/users/{userId}/role` | Change user role |
| 6 | `PUT` | `/api/Auth/users/{userId}/status` | Change account status |
