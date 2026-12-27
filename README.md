# DotnetCrm

API CRM sederhana untuk mengelola data **Company** menggunakan ASP.NET Core 10, EF Core, dan PostgreSQL.

## Menjalankan

```bash
dotnet restore
dotnet ef database update
dotnet run
```

Pastikan PostgreSQL berjalan dan sesuaikan `ConnectionStrings:DefaultConnection` di `appsettings.json`.

- API: `http://localhost:5202`
- Swagger/OpenAPI: `http://localhost:5202/openapi/v1.json`
- Scalar Docs (Development): `http://localhost:5202/docs`

## Endpoint Companies

| Method | Path | Deskripsi |
| --- | --- | --- |
| `POST` | `/api/companies` | Buat company baru |
| `GET` | `/api/companies` | Ambil semua company |
| `GET` | `/api/companies/{id}` | Ambil company berdasarkan ID |
| `PUT` | `/api/companies/{id}` | Update company |
| `DELETE` | `/api/companies/{id}` | Hapus company |

## Struktur

- `Models/` — entity domain
- `Data/` — `CrmDbContext` & konfigurasi EF Core
- `Migrations/` — migrasi skema database
- `DTOs/` — request payload
- `Controllers/` — endpoint API
