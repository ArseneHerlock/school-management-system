🏫 School Management System — Auth Service

Authentication and account management microservice for the School Management System, built with ASP.NET Core, ASP.NET Core Identity, JWT, PostgreSQL, and Docker.

1. 🐳 Docker Deployment
📥 Pull the Docker Image
docker pull arseneherlock/schoolmanagementsystem-authservice-api:latest
🚀 Run the Auth Service

After pulling the image, run:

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

The service will be available at:

http://localhost:8081
Check the running container
docker ps

View logs:

docker logs auth-service

Security note: The README should not contain the real PostgreSQL password, JWT signing key, or administrator password. Those values should be replaced with placeholders before publishing the repository publicly.

2. 🔐 Authentication APIs
POST /api/Auth/login

Purpose: Authenticate a user and return either a normal access token or a temporary password-change token.

First login
{
  "userName": "NS001",
  "password": "15082000"
}

Response:

{
  "accessToken": null,
  "passwordChangeToken": "...",
  "expiresAt": "2026-09-11T05:19:49.6591122Z",
  "requiresPasswordChange": true
}

If requiresPasswordChange is true, the user must change their initial password.

Normal login
{
  "userName": "NS001",
  "password": "NewPassword@123"
}

Response:

{
  "accessToken": "...",
  "passwordChangeToken": null,
  "expiresAt": "2026-09-11T06:00:00Z",
  "requiresPasswordChange": false
}
POST /api/Auth/users

Purpose: Allow an administrator to create a new user account.

The username and initial password are generated automatically:

Username → PersonId
Initial password → Date of birth in ddMMyyyy format
User is required to change the password on first login.
Request
{
  "personId": "NS001",
  "dateOfBirth": "2000-08-15",
  "email": "ns001@school.com",
  "role": "GIAO_VIEN"
}
Response
{
  "userId": "a3cfdcb4-5e1e-4362-a1b2-bf3a6124e9d2",
  "userName": "NS001",
  "email": "ns001@school.com",
  "role": "GIAO_VIEN"
}

Authorization: ADMIN

POST /api/Auth/change-initial-password

Purpose: Allow a newly created user to change their initial password.

The passwordChangeToken returned from the login API must be sent in the Authorization header.

Authorization: Bearer <passwordChangeToken>
Request
{
  "newPassword": "NewPassword@123",
  "confirmPassword": "NewPassword@123"
}
Response
{
  "message": "Initial password changed successfully."
}

After successful completion, the account no longer requires an initial password change.

PUT /api/Auth/users/{userId}/password

Purpose: Change the password of an existing account.

A normal authenticated user can change their own password. An administrator can change another user's password.

Authorization: Bearer <accessToken>
Request
{
  "currentPassword": "OldPassword@123",
  "newPassword": "NewPassword@456"
}
Response
{
  "message": "Password changed successfully."
}
PUT /api/Auth/users/{userId}/role

Purpose: Allow an administrator to change a user's system role.

Authorization: Bearer <accessToken>
Request
"GIAO_VIEN"

Available roles:

ADMIN
GIAO_VIEN
PHU_HUYNH
Response
{
  "message": "User role changed successfully."
}

Authorization: ADMIN

PUT /api/Auth/users/{userId}/status

Purpose: Allow an administrator to change the status of a user account.

Authorization: Bearer <accessToken>
Request
"Locked"

Available statuses:

Active
Inactive
Locked
Response
{
  "message": "User status changed successfully."
}

Authorization: ADMIN

🔑 Supported Roles
ADMIN
GIAO_VIEN
PHU_HUYNH
👤 Account Statuses
Active
Inactive
Locked

Note: Forgot Password / Password Reset is intentionally not included in the current API list and will be implemented later with email/SMS verification.
