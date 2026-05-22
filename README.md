# UniLMS — AI-Powered University Learning Management System

## Backend Documentation (ASP.NET Core 8 Web API)

---

## Table of Contents

1. [Project Overview](#1-project-overview)
2. [Architecture](#2-architecture)
3. [Technology Stack](#3-technology-stack)
4. [Project Structure](#4-project-structure)
5. [Database Schema](#5-database-schema)
6. [API Endpoints Reference](#6-api-endpoints-reference)
7. [Authentication & Authorization](#7-authentication--authorization)
8. [Core Features & Business Logic](#8-core-features--business-logic)
9. [Real-Time Communication (SignalR)](#9-real-time-communication-signalr)
10. [AI Microservice Integration](#10-ai-microservice-integration)
11. [File Storage (Supabase)](#11-file-storage-supabase)
12. [Setup & Configuration](#12-setup--configuration)
13. [Deployment Guide](#13-deployment-guide)
14. [Environment Variables](#14-environment-variables)

---

## 1. Project Overview

UniLMS is an intelligent Learning Management System designed for university students and administrators. It integrates a Retrieval-Augmented Generation (RAG) AI engine as an academic assistant. Administrators create courses and upload academic materials (PDFs, text), while enrolled students interact with an AI tutor that explains concepts, summarizes lectures, and generates multi-level quizzes — all strictly grounded in the provided curriculum.

### Key Capabilities

- Role-based access for Admins and Students
- Course creation, enrollment, and material management
- AI-powered chat assistant with RAG pipeline (context-isolated per course)
- File deduplication via SHA-256 hashing
- Real-time WebSocket communication for AI response streaming and notifications
- OTP-based password recovery via email

---

## 2. Architecture

The system follows a **Microservices Architecture** with two main components:

```
┌──────────────┐     HTTP/WS      ┌────────────────────┐    REST     ┌──────────────────┐
│   Frontend   │ ◄──────────────► │  Core Backend      │ ─────────► │  AI Microservice  │
│  (React/Next)│                  │  (ASP.NET Core 8)  │            │  (FastAPI/Python) │
└──────────────┘                  └────────┬───────────┘            └────────┬─────────┘
                                           │                                 │
                                           ▼                                 ▼
                                  ┌────────────────┐               ┌──────────────────┐
                                  │  PostgreSQL    │               │  pgvector        │
                                  │  (Supabase)    │               │  (Vector Store)  │
                                  └────────────────┘               └──────────────────┘
                                           │
                                           ▼
                                  ┌────────────────┐
                                  │  Supabase      │
                                  │  Storage       │
                                  │  (PDFs/Files)  │
                                  └────────────────┘
```

### Communication Flow (Student asks AI a question)

1. Frontend sends message via SignalR WebSocket (or HTTP POST)
2. Core Backend validates JWT, confirms enrollment, retrieves recent chat history
3. Core Backend forwards message + course_id + history to AI Microservice (REST)
4. AI Microservice queries pgvector for relevant chunks (filtered by course_id)
5. AI Microservice constructs prompt with context and queries LLM
6. Response flows back: AI Service → Core Backend → saves to DB → streams to student

---

## 3. Technology Stack

| Layer              | Technology                          |
|--------------------|-------------------------------------|
| Runtime            | .NET 8 / ASP.NET Core 8 Web API    |
| Database           | PostgreSQL (Supabase free tier)     |
| Vector DB          | pgvector extension (same Supabase)  |
| ORM                | Entity Framework Core 8             |
| Authentication     | JWT Bearer Tokens + BCrypt          |
| Real-Time          | SignalR (WebSockets)                |
| File Storage       | Supabase Storage                    |
| Email              | MailKit (SMTP)                      |
| AI Service         | FastAPI (Python) — separate repo    |
| API Docs           | Swagger / OpenAPI 3.0               |

---

## 4. Project Structure

```
UniLMS.API/
├── Controllers/
│   ├── AuthController.cs           # Register, Login, OTP, Password Reset
│   ├── CoursesController.cs        # CRUD Courses + Material Upload
│   ├── EnrollmentsController.cs    # Enroll/Unenroll + List
│   └── ChatController.cs           # Send message, Get/Clear history
├── Models/
│   ├── Entities/
│   │   ├── User.cs                 # User entity with Role enum
│   │   ├── Course.cs               # Course entity
│   │   ├── Enrollment.cs           # Many-to-Many User↔Course
│   │   ├── ChatMessage.cs          # Chat history with Role enum
│   │   ├── CourseMaterial.cs       # Uploaded files with hash
│   │   └── OtpToken.cs             # OTP for password reset
│   └── DTOs/
│       ├── Auth/AuthDtos.cs        # Register, Login, OTP DTOs
│       ├── Course/CourseDtos.cs    # Create, Update, Response DTOs
│       ├── Enrollment/EnrollmentDtos.cs
│       └── Chat/ChatDtos.cs        # Message, History, AI Request/Response
├── Data/
│   └── AppDbContext.cs             # EF Core DbContext with Fluent API
├── Services/
│   ├── Interfaces/
│   │   ├── IAuthService.cs
│   │   ├── ICourseService.cs
│   │   ├── IEnrollmentService.cs
│   │   ├── IChatService.cs
│   │   └── IUtilityServices.cs     # IEmailService + IFileStorageService
│   └── Implementations/
│       ├── AuthService.cs          # JWT generation, BCrypt, OTP logic
│       ├── CourseService.cs        # CRUD + Material upload + AI notify
│       ├── EnrollmentService.cs    # Enroll/Unenroll logic
│       ├── ChatService.cs          # Chat + AI Microservice integration
│       ├── EmailService.cs         # SMTP via MailKit
│       └── SupabaseStorageService.cs  # File upload/delete
├── Middleware/
│   └── ExceptionMiddleware.cs      # Global error handling
├── Hubs/
│   └── ChatHub.cs                  # SignalR hubs (Chat + Notifications)
├── Program.cs                      # App entry point, DI, middleware pipeline
├── appsettings.json                # Configuration template
├── UniLMS.API.csproj               # Project file with NuGet packages
└── .gitignore
```

---

## 5. Database Schema

### Entity Relationship

```
Users (1) ──────< Enrollments >────── (1) Courses
  │                                        │
  │ (1)                              (1)   │
  ▼                                        ▼
ChatMessages                        CourseMaterials
  (user_id, course_id)                (course_id, file_hash)

OtpTokens
  (email, otp_code, expires_at)
```

### Tables

#### Users
| Column        | Type         | Constraints                 |
|---------------|--------------|-----------------------------|
| Id            | UUID (PK)    | Auto-generated              |
| Name          | VARCHAR(100) | Required                    |
| Email         | VARCHAR(150) | Required, Unique            |
| PasswordHash  | TEXT         | BCrypt hashed               |
| Role          | ENUM         | Student (0) / Admin (1)     |
| CreatedAt     | TIMESTAMP    | Default: UTC Now            |

#### Courses
| Column           | Type         | Constraints              |
|------------------|--------------|--------------------------|
| Id               | UUID (PK)    | Auto-generated           |
| Title            | VARCHAR(200) | Required                 |
| Description      | VARCHAR(1000)|                          |
| CreatedAt        | TIMESTAMP    | Default: UTC Now         |
| CreatedByAdminId | UUID (FK)    | References Users.Id      |

#### Enrollments
| Column    | Type      | Constraints                          |
|-----------|-----------|--------------------------------------|
| Id        | UUID (PK) | Auto-generated                       |
| UserId    | UUID (FK) | References Users.Id, Cascade Delete  |
| CourseId  | UUID (FK) | References Courses.Id, Cascade Delete|
| EnrolledAt| TIMESTAMP | Default: UTC Now                     |

**Unique Constraint:** (UserId, CourseId) — prevents double enrollment.

#### ChatMessages
| Column      | Type      | Constraints                           |
|-------------|-----------|---------------------------------------|
| Id          | UUID (PK) | Auto-generated                        |
| UserId      | UUID (FK) | References Users.Id                   |
| CourseId    | UUID (FK) | References Courses.Id                 |
| Role        | ENUM      | User (0) / Bot (1)                    |
| MessageText | TEXT      | Required                              |
| Timestamp   | TIMESTAMP | Default: UTC Now                      |

**Index:** (UserId, CourseId, Timestamp) for fast history queries.

#### CourseMaterials
| Column      | Type         | Constraints                        |
|-------------|--------------|------------------------------------|
| Id          | UUID (PK)    | Auto-generated                     |
| CourseId    | UUID (FK)    | References Courses.Id              |
| FileName    | VARCHAR(300) | Original filename                  |
| FileUrl     | TEXT         | Supabase Storage public URL        |
| FileHash    | VARCHAR(64)  | SHA-256 hash for deduplication     |
| FileSize    | BIGINT       | File size in bytes                 |
| ContentType | TEXT         | MIME type                          |
| IsVectorized| BOOLEAN      | Whether AI service processed it    |
| UploadedAt  | TIMESTAMP    | Default: UTC Now                   |

**Unique Constraint:** (CourseId, FileHash) — prevents duplicate uploads per course.

#### OtpTokens
| Column    | Type         | Constraints       |
|-----------|--------------|--------------------|
| Id        | UUID (PK)    | Auto-generated     |
| Email     | VARCHAR(150) | Required           |
| OtpCode   | VARCHAR(6)   | 6-digit code       |
| ExpiresAt | TIMESTAMP    | 10 minutes from creation |
| IsUsed    | BOOLEAN      | Default: false     |
| CreatedAt | TIMESTAMP    | Default: UTC Now   |

---

## 6. API Endpoints Reference

### Authentication (`/api/auth`)

| Method | Endpoint               | Auth     | Role   | Description                    |
|--------|------------------------|----------|--------|--------------------------------|
| POST   | `/api/auth/register`   | Public   | —      | Register a new student account |
| POST   | `/api/auth/login`      | Public   | —      | Login and receive JWT token    |
| POST   | `/api/auth/forgot-password` | Public | —   | Send OTP to email              |
| POST   | `/api/auth/reset-password`  | Public | —   | Reset password using OTP       |
| POST   | `/api/auth/change-password` | Bearer | Any  | Change password (logged in)    |

#### Register Request
```json
{
  "name": "Ahmed Ali",
  "email": "ahmed@university.edu",
  "password": "SecurePass123"
}
```

#### Login Response
```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "name": "Ahmed Ali",
  "email": "ahmed@university.edu",
  "role": "Student",
  "userId": "550e8400-e29b-41d4-a716-446655440000"
}
```

---

### Courses (`/api/courses`)

| Method | Endpoint                            | Auth   | Role  | Description              |
|--------|-------------------------------------|--------|-------|--------------------------|
| POST   | `/api/courses`                      | Bearer | Admin | Create a new course      |
| GET    | `/api/courses`                      | Bearer | Any   | List all courses         |
| GET    | `/api/courses/{id}`                 | Bearer | Any   | Get course details       |
| PUT    | `/api/courses/{id}`                 | Bearer | Admin | Update course info       |
| DELETE | `/api/courses/{id}`                 | Bearer | Admin | Delete a course          |
| POST   | `/api/courses/{courseId}/materials`  | Bearer | Admin | Upload material (PDF)    |
| GET    | `/api/courses/{courseId}/materials`  | Bearer | Any   | List course materials    |
| DELETE | `/api/courses/materials/{materialId}` | Bearer | Admin | Delete a material      |

#### Upload Material
- **Content-Type:** `multipart/form-data`
- **Field:** `file` (PDF, DOCX, TXT)
- Automatic SHA-256 deduplication
- Triggers async vectorization in AI service

---

### Enrollments (`/api/enrollments`)

| Method | Endpoint                                  | Auth   | Role    | Description             |
|--------|-------------------------------------------|--------|---------|-------------------------|
| POST   | `/api/enrollments`                        | Bearer | Any     | Enroll in a course      |
| DELETE | `/api/enrollments/{courseId}`              | Bearer | Any     | Unenroll from course    |
| GET    | `/api/enrollments/my`                     | Bearer | Any     | My enrolled courses     |
| GET    | `/api/enrollments/course/{courseId}/students` | Bearer | Admin | List enrolled students  |

---

### Chat (`/api/chat`)

| Method | Endpoint                      | Auth   | Role | Description                |
|--------|-------------------------------|--------|------|----------------------------|
| POST   | `/api/chat/send`              | Bearer | Any  | Send message to AI         |
| GET    | `/api/chat/history/{courseId}` | Bearer | Any  | Get chat history (paginated)|
| DELETE | `/api/chat/history/{courseId}` | Bearer | Any  | Clear chat history         |

#### Send Message Request
```json
{
  "courseId": "550e8400-e29b-41d4-a716-446655440000",
  "message": "Explain the concept of polymorphism"
}
```

#### AI Response
```json
{
  "response": "Based on your course materials, polymorphism is...",
  "sources": ["lecture_05.pdf - page 12", "lecture_05.pdf - page 14"]
}
```

---

### SignalR Hubs

| Hub                    | Path                  | Description                    |
|------------------------|-----------------------|--------------------------------|
| ChatHub                | `/hubs/chat`          | Real-time AI chat streaming    |
| NotificationHub        | `/hubs/notifications` | Material upload notifications  |

#### ChatHub Methods

| Method         | Direction       | Payload                         |
|----------------|-----------------|---------------------------------|
| `SendMessage`  | Client → Server | `SendMessageDto`                |
| `ReceiveMessage` | Server → Client | `{ role, messageText, sources, timestamp }` |
| `MessageProcessing` | Server → Client | `{ status: "processing" }`  |
| `MessageError` | Server → Client | `{ error: "message" }`         |
| `JoinCourseRoom` | Client → Server | `courseId` (string)           |
| `LeaveCourseRoom`| Client → Server | `courseId` (string)           |

**Connection:** `wss://your-api.com/hubs/chat?access_token=JWT_TOKEN`

---

## 7. Authentication & Authorization

### JWT Token Structure

Tokens are signed with HMAC-SHA256 and contain:
- `sub` (NameIdentifier): User ID (GUID)
- `email`: User email
- `name`: User display name  
- `role`: "Admin" or "Student"
- `exp`: Expiration (7 days from issuance)

### Role-Based Access

| Action                    | Student | Admin |
|---------------------------|---------|-------|
| Register / Login          | ✅      | ✅    |
| View courses              | ✅      | ✅    |
| Enroll in course          | ✅      | ✅    |
| Chat with AI              | ✅      | ✅    |
| Create / Edit courses     | ❌      | ✅    |
| Upload materials          | ❌      | ✅    |
| Delete materials          | ❌      | ✅    |
| View enrolled students    | ❌      | ✅    |

### Password Recovery Flow

1. User submits email to `/api/auth/forgot-password`
2. System generates 6-digit OTP, stores it with 10-min expiry
3. OTP is sent to user's email via SMTP
4. User submits OTP + new password to `/api/auth/reset-password`
5. System validates OTP (not expired, not used), updates password

---

## 8. Core Features & Business Logic

### File Upload & Deduplication

When an admin uploads a material to a course:

1. File is received as `multipart/form-data`
2. SHA-256 hash is computed from file bytes
3. Database is checked for existing hash under the same `course_id`
4. If duplicate → `400 Bad Request` with error message
5. If new → file is uploaded to Supabase Storage bucket `course-materials`
6. Material record is saved with `IsVectorized = false`
7. AI Microservice is notified asynchronously (fire-and-forget) to ingest the file
8. Once AI confirms ingestion, `IsVectorized` is set to `true`

### Chat Context Isolation

Every AI query is scoped to a single course:
- Chat history is filtered by `(userId, courseId)`
- The AI Microservice receives `course_id` and filters vector search accordingly
- Students cannot access AI knowledge from courses they're not enrolled in
- Last 10 messages (5 exchanges) are sent as conversation memory

### Admin Ownership

- Only the admin who created a course can update or delete it
- Only the course creator can upload or delete materials
- This is enforced at the service layer, not just the controller

---

## 9. Real-Time Communication (SignalR)

### ChatHub Workflow

```
Student                    Server                    AI Service
   │                         │                          │
   │── JoinCourseRoom ──────►│                          │
   │── SendMessage ─────────►│                          │
   │◄── MessageProcessing ──│                          │
   │                         │── POST /chat ───────────►│
   │                         │◄── AI Response ──────────│
   │                         │── Save to DB             │
   │◄── ReceiveMessage ─────│                          │
```

### NotificationHub

Used to push notifications to enrolled students when:
- Admin uploads new material to a course
- Course details are updated

The admin's action triggers a broadcast to the `course_{courseId}` group.

---

## 10. AI Microservice Integration

The Core Backend communicates with the AI Microservice (FastAPI) via HTTP REST.

### Endpoints Called

| Purpose          | Method | URL        | Payload                              |
|------------------|--------|------------|--------------------------------------|
| Ingest Material  | POST   | `/ingest`  | `{ material_id, course_id, file_url, file_name }` |
| Chat with AI     | POST   | `/chat`    | `{ message, course_id, history[] }`  |

### HttpClient Configuration

- Named client: `"AiService"`
- Base URL: configured via `AiService:BaseUrl` in appsettings
- Timeout: 120 seconds (AI responses can be slow)
- Retry policy can be added via Polly for production

### AI Request Format

```json
{
  "message": "What is polymorphism?",
  "course_id": "550e8400-...",
  "history": [
    { "role": "user", "content": "What is OOP?" },
    { "role": "assistant", "content": "OOP stands for..." }
  ]
}
```

---

## 11. File Storage (Supabase)

### Configuration

- **Bucket:** `course-materials` (must be created in Supabase dashboard)
- **Access:** Public URLs for enrolled students to download
- **Organization:** Files stored as `{courseId}/{guid}_{originalFilename}`

### Storage Operations

| Operation | Method                           |
|-----------|----------------------------------|
| Upload    | `supabase.Storage.From(bucket).Upload(bytes, path)` |
| Get URL   | `supabase.Storage.From(bucket).GetPublicUrl(path)`   |
| Delete    | `supabase.Storage.From(bucket).Remove(paths[])`      |

### Supabase Setup Requirements

1. Create a new Supabase project (free tier)
2. Go to Storage → Create bucket `course-materials` (set as public)
3. Copy Project URL, Anon Key, and Service Role Key
4. Copy the database connection string from Settings → Database

---

## 12. Setup & Configuration

### Prerequisites

- .NET 8 SDK
- Supabase account (free tier)
- Gmail account with App Password (for SMTP)
- AI Microservice running (FastAPI)

### Quick Start

```bash
# 1. Clone the repository
git clone https://github.com/your-repo/UniLMS.API.git
cd UniLMS.API

# 2. Update appsettings.json with your credentials
#    - Supabase connection string
#    - Supabase URL + keys
#    - JWT secret (min 32 chars)
#    - SMTP credentials

# 3. Restore packages
dotnet restore

# 4. Create initial migration
dotnet ef migrations add InitialCreate

# 5. Apply migration (or let auto-migrate handle it in dev)
dotnet ef database update

# 6. Run
dotnet run
```

The API will be available at `http://localhost:5000` with Swagger at `/swagger`.

### Creating an Admin User

The first registered user is a Student by default. To create an admin:

**Option A:** Register normally, then update the role directly in Supabase SQL Editor:
```sql
UPDATE "Users" SET "Role" = 1 WHERE "Email" = 'admin@university.edu';
```

**Option B:** Add a seed data method in `AppDbContext` or create an admin-creation endpoint secured by a setup key.

---

## 13. Deployment Guide

### Free Deployment Stack

| Service         | Platform         | Tier      | Purpose                    |
|-----------------|------------------|-----------|----------------------------|
| Core Backend    | Render.com       | Free      | ASP.NET Core Web API       |
| AI Microservice | Render.com       | Free      | FastAPI Python service     |
| Database        | Supabase         | Free      | PostgreSQL + pgvector      |
| File Storage    | Supabase Storage | Free (1GB)| PDFs and course materials  |
| Frontend        | Vercel           | Free      | React/Next.js app          |

### Render.com Deployment

1. Push code to GitHub
2. Create a new Web Service on Render
3. Connect your GitHub repo
4. Set build command: `dotnet publish -c Release -o out`
5. Set start command: `dotnet out/UniLMS.API.dll`
6. Add environment variables (see section 14)
7. Set the .NET runtime to 8.0

### Environment Variables for Production

Set these in your hosting platform's environment variables panel (never commit secrets):

```
ConnectionStrings__DefaultConnection=Host=...;Port=5432;...
Supabase__Url=https://xxx.supabase.co
Supabase__ServiceRoleKey=eyJ...
Jwt__Secret=your-32-char-secret
Email__SmtpHost=smtp.gmail.com
Email__SmtpPort=587
Email__SmtpUser=your-email@gmail.com
Email__SmtpPass=your-app-password
AiService__BaseUrl=https://your-ai-service.onrender.com
```

---

## 14. Environment Variables

| Variable                                | Required | Description                          |
|-----------------------------------------|----------|--------------------------------------|
| `ConnectionStrings:DefaultConnection`   | Yes      | Supabase PostgreSQL connection string|
| `Supabase:Url`                          | Yes      | Supabase project URL                 |
| `Supabase:AnonKey`                      | Yes      | Supabase anonymous/public key        |
| `Supabase:ServiceRoleKey`               | Yes      | Supabase service role key (admin)    |
| `Jwt:Secret`                            | Yes      | JWT signing secret (min 32 chars)    |
| `Jwt:Issuer`                            | Yes      | JWT issuer (default: UniLMS.API)     |
| `Jwt:Audience`                          | Yes      | JWT audience (default: UniLMS.Client)|
| `Email:SmtpHost`                        | Yes      | SMTP server host                     |
| `Email:SmtpPort`                        | Yes      | SMTP server port                     |
| `Email:SmtpUser`                        | Yes      | SMTP username                        |
| `Email:SmtpPass`                        | Yes      | SMTP password / app password         |
| `Email:SenderName`                      | No       | Display name for sent emails         |
| `Email:SenderEmail`                     | No       | From email address                   |
| `AiService:BaseUrl`                     | Yes      | AI Microservice URL                  |
| `Cors:AllowedOrigins`                   | Yes      | Allowed frontend origins (array)     |

