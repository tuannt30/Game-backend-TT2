# GAM106 – Đề thi thử 2: Hệ thống Quản lý Bang hội Game Online

Backend ASP.NET Core Web API (C#) dùng **Entity Framework Core** + **MySQL**, xác thực **JWT qua HttpOnly Cookie**, phân quyền đọc trực tiếp từ CSDL theo thời gian thực (Real-time Authorization).

---

## 1. Yêu cầu môi trường

- [.NET SDK 9.0](https://dotnet.microsoft.com/download) trở lên
- MySQL Server 8.x (đang chạy ở `localhost:3306`)
- Công cụ EF Core CLI (nếu muốn chạy migration bằng tay):

```bash
dotnet tool install --global dotnet-ef
```

---

## 2. Cấu hình kết nối MySQL

### 2.1. Tạo database (không bắt buộc – Migration sẽ tự tạo)

```sql
CREATE DATABASE IF NOT EXISTS GuildGameDb
  CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
```

### 2.2. Cấu hình chuỗi kết nối

File `appsettings.json` chỉ chứa **giá trị mẫu an toàn** (mật khẩu là `CHANGE_ME`).

Mật khẩu MySQL thật của máy local nằm trong `appsettings.Development.json` (file này **đã được gitignore**, không đẩy lên Git).

Sao chép file mẫu rồi sửa mật khẩu:

```powershell
Copy-Item appsettings.Development.example.json appsettings.Development.json
```

Nội dung cần sửa trong `appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=3306;Database=GuildGameDb;User=root;Password=MAT_KHAU_MYSQL_CUA_BAN;"
  }
}
```

> Có thể dùng `User Secrets` hoặc biến môi trường `ConnectionStrings__DefaultConnection` thay cho file trên.

### 2.3. Cấu hình JWT

Trong `appsettings.json` (hoặc `appsettings.Development.json`):

```json
"Jwt": {
  "Key": "ChuoiBiMatToiThieu32KyTu_KhongDuocDeLoRaNgoai!",
  "Issuer": "GuildGameApi",
  "Audience": "GuildGameClient",
  "ExpireMinutes": 480
}
```

---

## 3. Chạy Migration & Seed dữ liệu

Ứng dụng **tự động** chạy `Database.Migrate()` và seed dữ liệu khi khởi động (idempotent – chạy lại không lỗi, không nhân đôi dữ liệu).

Nếu muốn chạy thủ công:

```bash
# Tạo migration (đã có sẵn InitialCreate trong repo)
dotnet ef migrations add InitialCreate

# Cập nhật CSDL
dotnet ef database update
```

---

## 4. Khởi động API

```bash
# Tại thư mục Game-backend-Thithu2
dotnet restore
dotnet build
dotnet run
```

Mặc định API chạy tại: `http://localhost:5199` (xem `Properties/launchSettings.json`).

### 4.1. Chạy lại từ đầu (dành cho giám khảo)

```powershell
# 1. Dừng API đang chạy trên cổng 5199 (nếu có)
Get-NetTCPConnection -LocalPort 5199 -ErrorAction SilentlyContinue |
    Select-Object -ExpandProperty OwningProcess -Unique |
    ForEach-Object { Stop-Process -Id $_ -Force -ErrorAction SilentlyContinue }

# 2. Xóa DB cũ (nhập mật khẩu MySQL khi được hỏi)
mysql -u root -p -e "DROP DATABASE IF EXISTS GuildGameDb;"

# 3. Build
cd C:\backend\Game-backend-Thithu2
dotnet build

# 4. Chạy API trên cổng 5199
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --urls http://localhost:5199
```

Lần chạy đầu ứng dụng tự `Database.Migrate()` + seed dữ liệu (admin, player1..player10, 2 bang, 3 JoinRequest).

**Swagger UI:** http://localhost:5199/swagger

**Tài khoản test mẫu:**

| Username | Mật khẩu | Vai trò | Bang hội |
|----------|----------|---------|----------|
| `admin` | `Abc@123` | Admin | – |
| `player1` | `Abc@123` | Leader | DragonSlayers |
| `player2` | `Abc@123` | Officer | DragonSlayers |
| `player5` | `Abc@123` | Leader | ShadowGuild |
| `player8` | `Abc@123` | Player | Chưa có bang |

Danh sách đầy đủ ở [mục 5](#5-tài-khoản--dữ-liệu-khởi-tạo).

### Swagger UI

Mở trình duyệt: **http://localhost:5199/swagger**

- Đăng nhập qua `POST /api/auth/login` → trình duyệt tự lưu **HttpOnly Cookie**, các request sau trong Swagger UI dùng luôn cookie đó.
- Nếu muốn test bằng header: bấm **Authorize**, nhập `Bearer <token>` (lấy từ response header `Set-Cookie` khi login, hoặc gọi bằng curl/Postman).

### Xác thực Swagger (JwtCookie scheme)

File `Security/NoopAuthHandler.cs` đăng ký scheme `JwtCookie` để Swagger hiểu cookie `access_token` → bấm **Authorize** → chọn `JwtCookie` → test các endpoint có `[Authorize]` mà không cần copy token thủ công.

---

## 5. Tài khoản & dữ liệu khởi tạo

| Username | Mật khẩu | Vai trò | Bang hội |
|----------|----------|---------|----------|
| `admin` | `Abc@123` | Admin | – |
| `player1` | `Abc@123` | Leader | DragonSlayers |
| `player2` | `Abc@123` | Officer | DragonSlayers |
| `player3` | `Abc@123` | Member | DragonSlayers |
| `player4` | `Abc@123` | Member | DragonSlayers |
| `player5` | `Abc@123` | Leader | ShadowGuild |
| `player6` | `Abc@123` | Officer | ShadowGuild |
| `player7` | `Abc@123` | Member | ShadowGuild |
| `player8`, `player9`, `player10` | `Abc@123` | Player | Chưa có bang |

- Mọi tài khoản có **1000 Gold**. Mật khẩu lưu dạng **BCrypt hash**.
- Có sẵn 3 `JoinRequest` với đủ trạng thái `Pending`, `Accepted`, `Rejected`.

---

## 6. Danh sách Endpoint

### Auth (`/api/auth`)
| Method | Route | Mô tả |
|--------|-------|-------|
| POST | `/register` | Đăng ký (Username 4–20 chữ/số, mật khẩu ≥ 6) |
| POST | `/login` | Đăng nhập, set HttpOnly Cookie |
| GET | `/me` | Thông tin cá nhân + bang hội (nếu có) |
| POST | `/change-password` | Đổi mật khẩu – thu hồi token cũ |
| POST | `/logout` | Đăng xuất – thu hồi token + xóa cookie |

### Guilds (`/api/guilds`) – cần đăng nhập
| Method | Route | Quyền | Mô tả |
|--------|-------|-------|-------|
| GET | `?page=&pageSize=&search=` | Mọi người | Danh sách bang (pageSize tối đa 20) |
| POST | `/` | Player | Tạo bang (phí 500 Gold, Transaction) |
| POST | `/{guildId}/join-requests` | Player | Gửi đơn xin gia nhập |
| GET | `/my-requests` | Player | Đơn của mình (mới nhất trước) |
| DELETE | `/my-requests/{requestId}` | Player | Hủy đơn Pending |
| GET | `/my-guild/members` | Thành viên | Danh sách thành viên (Leader→Officer→Member) |
| POST | `/my-guild/contribute` | Thành viên | Góp vàng (Transaction) |
| POST | `/my-guild/leave` | Thành viên | Rời bang |
| GET | `/my-guild/requests` | Officer/Leader | Đơn Pending của bang |
| POST | `/my-guild/requests/{id}/accept` | Officer/Leader | Duyệt đơn |
| POST | `/my-guild/requests/{id}/reject` | Officer/Leader | Từ chối đơn |
| DELETE | `/my-guild/members/{playerId}` | Officer/Leader | Đuổi thành viên |
| PUT | `/my-guild` | Leader | Đổi tên + MaxMembers (10–50) |
| PUT | `/my-guild/members/{playerId}/rank` | Leader | Thăng/giáng chức (tối đa 3 Officer) |
| POST | `/my-guild/transfer-leadership` | Leader | Nhường chức Leader (Transaction) |
| DELETE | `/my-guild` | Leader | Giải tán bang (Transaction) |

### Admin (`/api/admin`) – chỉ Admin
| Method | Route | Mô tả |
|--------|-------|-------|
| GET | `/players?page=&pageSize=&search=` | Danh sách người chơi |
| PUT | `/players/{playerId}/lock` | Khóa/mở khóa tài khoản |

---

## 7. Bảo mật & Phân quyền Real-time

- JWT lưu trong **HttpOnly Cookie** `access_token` (không trả token trong JSON body).
- Mỗi request, middleware `RealtimeAuthMiddleware` truy vấn CSDL để kiểm tra:
  - `IsLocked` → `401 { "message": "Tài khoản đã bị khóa" }`
  - `TokenVersion` → `401 { "message": "Phiên đăng nhập đã hết hạn hoặc không hợp lệ" }`
  - `Role` đọc từ DB (không tin claim trong token cũ).
- `Rank` trong bang được đọc lại từ CSDL ở mỗi thao tác → giáng chức/đuổi/nhường chức có hiệu lực ngay.
- Đổi mật khẩu hoặc đăng xuất sẽ tăng `TokenVersion` → mọi token cũ mất hiệu lực tức thì.
- Mọi lỗi trả về JSON `{ "message": "..." }` bằng tiếng Việt có dấu.

---

## 8. Kiểm tra nhanh bằng Swagger

1. `POST /api/auth/login` với `{ "username": "player1", "password": "Abc@123" }`.
2. `GET /api/auth/me` → xem profile + `GuildName: DragonSlayers`, `Rank: Leader`.
3. `GET /api/guilds` → danh sách 2 bang, có `totalItems`, `totalPages`.
4. `POST /api/guilds/my-guild/contribute` với `{ "amount": 100 }` → kiểm tra Gold giảm, Treasury tăng.
5. Login `admin` → `GET /api/admin/players`, `PUT /api/admin/players/2/lock` → thử gọi API khác bằng `player2` → nhận `401 Tài khoản đã bị khóa`.

> Swagger UI: http://localhost:5199/swagger

### 8.1. Checklist test thủ công

| # | Thao tác | Kết quả mong đợi |
|---|----------|------------------|
| 1 | Gọi `GET /api/guilds` khi chưa login | `401` |
| 2 | Đăng ký trùng username (khác hoa/thường) | `409` |
| 3 | Đăng ký username < 4 ký tự | `400` |
| 4 | Login `player1` | `200`, chỉ có `Set-Cookie` HttpOnly, body không chứa token |
| 5 | `GET /api/guilds?pageSize=99` | `pageSize=20`, có `totalItems`, `totalPages` |
| 6 | `player8` tạo bang | `400` (không đủ 500 Gold) |
| 7 | `player5` tạo bang | `201`, Gold còn 500, `Rank=Leader`, `MaxMembers=10` |
| 8 | Gửi đơn → xem đơn → hủy đơn Pending | `200`/`200`/`200`, `Status=Cancelled` |
| 9 | Góp vàng vượt quá số Gold đang có | `400` |
| 10 | Góp 100 vàng | `200`, Gold −100, `ContributedGold` +100, Treasury +100 |
| 11 | Leader thăng chức 4 người thành Officer | 3 lần `200`, lần 4 → `400` |
| 12 | Giáng chức Officer bằng phiên đang mở, rồi dùng phiên đó duyệt đơn | `403` ngay (Rank đọc lại từ DB) |
| 13 | Giải tán bang khi còn thành viên khác | `400` |
| 14 | Admin gọi `POST /api/guilds` | `403` |
| 15 | Admin tự khóa chính mình | `400` |
| 16 | Admin khóa `player2`, rồi `player2` gọi `GET /api/auth/me` | `200` rồi `401` |
| 17 | Logout rồi dùng lại cookie cũ | `401` |
| 18 | Đổi mật khẩu rồi dùng cookie cũ | `401` |

---

## 9. Cấu trúc thư mục

```
Game-backend-Thithu2/
├── Controllers/        # AuthController, GuildsController, AdminController
├── DTOs/               # Request/Response DTOs (không trả Entity)
├── Data/               # AppDbContext, DbInitializer (seed)
├── Middlewares/        # ExceptionHandlingMiddleware, AppException
├── Models/             # Player, Guild, GuildMember, JoinRequest
├── Security/           # JwtTokenService, RealtimeAuthMiddleware, NoopAuthHandler
├── Services/           # AuthService, GuildService, AdminService
├── Migrations/         # EF Core Migrations
├── appsettings.json
├── appsettings.Development.example.json
├── .gitignore
└── Program.cs
```
