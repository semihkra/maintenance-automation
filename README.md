<p align="center">
  <h1 align="center">🔧 MaintenanceAutomation</h1>
  <p align="center">
    <strong>Bakım Şirketleri İçin Takip ve Finans Otomasyonu</strong><br/>
    <em>Maintenance Tracking & Financial Automation Platform for Service Companies</em>
  </p>
  <p align="center">
    <img src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet" alt=".NET 8" />
    <img src="https://img.shields.io/badge/EF%20Core-8.0-purple" alt="EF Core" />
    <img src="https://img.shields.io/badge/MediatR-CQRS-blue" alt="MediatR" />
    <img src="https://img.shields.io/badge/Hangfire-Scheduler-orange" alt="Hangfire" />
    <img src="https://img.shields.io/badge/RabbitMQ-Messaging-FF6600?logo=rabbitmq" alt="RabbitMQ" />
    <img src="https://img.shields.io/badge/JWT-Auth-green" alt="JWT" />
    <img src="https://img.shields.io/badge/Serilog-Logging-2E86C1" alt="Serilog" />
  </p>
</p>

---

## 📋 İçindekiler / Table of Contents

- [Hakkında / About](#-hakkında--about)
- [Özellikler / Features](#-özellikler--features)
- [Mimari / Architecture](#️-mimari--architecture)
- [Teknoloji Yığını / Tech Stack](#-teknoloji-yığını--tech-stack)
- [Kurulum / Installation](#-kurulum--installation)
- [Yapılandırma / Configuration](#-yapılandırma--configuration)
- [Çalıştırma / Running](#-çalıştırma--running)
- [API Referansı / API Reference](#-api-referansı--api-reference)
- [Rol Sistemi / Role System](#-rol-sistemi--role-system)
- [Proje Yapısı / Project Structure](#-proje-yapısı--project-structure)
- [Ekran Görüntüleri / Screenshots](#-ekran-görüntüleri--screenshots)

---

## 📖 Hakkında / About

**MaintenanceAutomation**, bakım hizmeti veren şirketlerin müşteri-cihaz takibi, periyodik bakım planlaması, teknisyen atama, finansal analiz ve otomatik bildirim süreçlerini tek bir platformda yönetmelerini sağlayan **full-stack web uygulamasıdır**.

Proje **Clean Architecture** prensiplerine göre tasarlanmış olup, **CQRS (Command Query Responsibility Segregation)** pattern'i ile yapılandırılmıştır. Asansör, kombi ve su arıtma cihazı gibi farklı cihaz tiplerini destekler.

> **MaintenanceAutomation** is a full-stack web application that allows maintenance service companies to manage customer-device tracking, periodic maintenance scheduling, technician assignments, financial analysis, and automated notification processes on a single platform.

---

## ✨ Özellikler / Features

### 🏢 İş Yönetimi / Business Management
- **Müşteri Yönetimi** — Müşteri CRUD, arama, durum yönetimi (aktif/pasif)
- **Cihaz Yönetimi** — Asansör, Kombi ve Su Arıtma cihazları; kategori bazlı özel alanlarla
- **Bakım Planlaması** — Periyodik bakım, arıza tamir, filtre değişim görevleri
- **Teknisyen Atama** — Görev oluştur → Teknisyen ata → Tamamla iş akışı
- **Finansal Takip** — Personel maliyeti, servis ücreti, ek maliyet kalemleri, kâr/zarar hesaplaması

### 🔐 Güvenlik / Security
- **JWT Kimlik Doğrulama** — Token bazlı güvenli erişim
- **Rol Tabanlı Yetkilendirme (RBAC)** — Admin, İşletme Sahibi, Teknisyen rolleri
- **AES-256 Şifreleme** — Hassas müşteri verileri (e-posta, telefon) şifreli saklanır
- **Bildirim Log Maskeleme** — Alıcı adresleri logda maskelenir

### 📊 Raporlama ve Dashboard
- **Gösterge Paneli** — Anlık KPI metrikleri (müşteri, cihaz, bakım, kâr/zarar)
- **Aylık Kâr/Zarar Raporu** — İşletme bazlı finansal analiz
- **Yaklaşan Bakımlar** — Zamanında bakım yapılması için öncelik sıralaması
- **Admin Breakdown** — İşletme sahipleri bazında gelir/kâr dağılımı

### ⚡ Otomasyon / Automation
- **Hangfire** — Günlük otomatik bakım tarama job'u
- **RabbitMQ** — Asenkron e-posta bildirim kuyruğu
- **SMTP E-posta** — Bakım hatırlatma e-postaları
- **Otomatik Bildirimler** — Yaklaşan ve geciken bakımlar için uyarılar

---

## 🏗️ Mimari / Architecture

Proje **Clean Architecture** (Onion Architecture) prensiplerine göre organize edilmiştir:

```
MaintenanceAutomation.sln
│
├── MaintenanceAutomation.Domain            # Entity'ler, Enum'lar
│   ├── Entities/                           # AppUser, Customer, Device, MaintenanceRecord, ...
│   └── Enums/                              # UserRole, DeviceCategory, MaintenanceStatus, ...
│
├── MaintenanceAutomation.Application       # CQRS, Use-Case'ler, Doğrulamalar
│   ├── Features/                           # Auth, Customers, Devices, Maintenance, ...
│   │   └── [Feature]/Commands|Queries/     # MediatR Handlers
│   ├── DTOs/                               # Veri Transfer Nesneleri
│   ├── Interfaces/                         # Repository & Servis Sözleşmeleri
│   └── Common/                             # Validation Pipeline Behavior
│
├── MaintenanceAutomation.Infrastructure    # Veritabanı, Harici Servisler
│   ├── Persistence/                        # AppDbContext, Repository Implementation
│   ├── Config/                             # EF Core Entity Configurations
│   ├── Services/                           # JWT, Encryption, Email, RabbitMQ, ...
│   ├── Jobs/                               # Hangfire Job'ları
│   ├── Messaging/                          # RabbitMQ Consumer
│   └── Migrations/                         # EF Core Migration'ları
│
├── MaintenanceAutomation.WebApi            # REST API, Middleware
│   ├── Controllers/                        # 8 API Controller
│   ├── wwwroot/                            # Frontend (Production)
│   └── Program.cs                          # Uygulama bootstrap
│
├── MaintenanceAutomation.Tests             # Unit Testler (xUnit + Moq)
│
└── docker-compose.yml                      # RabbitMQ container
```

---

## 🛠 Teknoloji Yığını / Tech Stack

| Katman | Teknoloji |
|--------|-----------|
| **Runtime** | .NET 8, ASP.NET Core 8 |
| **ORM** | Entity Framework Core 8 |
| **Veritabanı** | SQL Server (MSSQL / LocalDB) |
| **CQRS** | MediatR |
| **Doğrulama** | FluentValidation |
| **Loglama** | Serilog (Console + Structured) |
| **Kimlik Doğrulama** | JWT Bearer Tokens |
| **Şifreleme** | AES-256 (CBC Mode) |
| **Görev Zamanlama** | Hangfire |
| **Mesaj Kuyruğu** | RabbitMQ |
| **API Dokümantasyon** | Swagger / OpenAPI |
| **Container** | Docker Compose (RabbitMQ) |
| **Frontend** | Vanilla JS SPA |
| **Test** | xUnit + Moq |

---

## 🚀 Kurulum / Installation

### Gereksinimler / Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (LocalDB, Express veya Full)
- [Docker](https://www.docker.com/) (RabbitMQ için, opsiyonel)
- [RabbitMQ](https://www.rabbitmq.com/) (Docker veya yerel kurulum)

### 1. Projeyi Klonlayın

```bash
git clone https://github.com/your-username/MaintenanceAutomation.git
cd MaintenanceAutomation
```

### 2. Bağımlılıkları Yükleyin

```bash
dotnet restore
```

### 3. Veritabanını Oluşturun

```bash
dotnet ef database update \
  --project MaintenanceAutomation.Infrastructure \
  --startup-project MaintenanceAutomation.WebApi
```

### 4. RabbitMQ'yu Başlatın (Opsiyonel)

```bash
docker-compose up -d
```

> RabbitMQ Management UI: `http://localhost:15672` (guest/guest)

---

## ⚙️ Yapılandırma / Configuration

### Hassas Bilgiler / Secrets

Proje, hassas bilgileri ana `appsettings.json` dosyasından ayırmak için **overlay config** yöntemi kullanır.

**1.** `appsettings.Secret.json.example` dosyasını kopyalayın:

```bash
cd MaintenanceAutomation.WebApi
cp appsettings.Secret.json.example appsettings.Secret.json
```

**2.** `appsettings.Secret.json` içindeki değerleri kendi bilgilerinizle güncelleyin:

```json
{
  "ConnectionStrings": {
    "Mssql": "Server=YOUR_SERVER;Database=MaintenanceAutomationDb;..."
  },
  "Jwt": {
    "Secret": "your-super-secret-jwt-key-minimum-32-chars"
  },
  "Encryption": {
    "Key": "your-32-character-encryption-key",
    "IV": "your-16-char-iv!!"
  },
  "EmailSettings": {
    "From": "your-email@gmail.com",
    "User": "your-email@gmail.com",
    "Password": "your-gmail-app-password"
  }
}
```

> ⚠️ `appsettings.Secret.json` dosyası `.gitignore`'a eklenmiştir ve **repo'ya dahil edilmez**.

### Yapılandırma Parametreleri

| Parametre | Açıklama | Varsayılan |
|-----------|----------|------------|
| `Jwt:Secret` | JWT imzalama anahtarı (min. 32 karakter) | — |
| `Jwt:ExpiryMinutes` | Token geçerlilik süresi (dakika) | `1440` |
| `Encryption:Key` | AES-256 şifreleme anahtarı (32 karakter) | — |
| `Encryption:IV` | AES-256 IV (16 karakter) | — |
| `Notification:LeadDays` | Bakım hatırlatma öncesi gün sayısı | `7` |
| `Notification:DailyScanHour` | Günlük tarama saati (24h) | `9` |
| `EmailSettings:Enabled` | E-posta bildirim aktif/pasif | `true` |
| `RabbitMq:Host` | RabbitMQ sunucu adresi | `localhost` |
| `RabbitMq:QueueName` | E-posta kuyruk adı | `maintenance.email` |

---

## 🖥 Çalıştırma / Running

```bash
dotnet run --project MaintenanceAutomation.WebApi
```

Uygulama varsayılan olarak şu adreslerde çalışır:
- **Web UI**: `https://localhost:7xxx` veya `http://localhost:5xxx`
- **Swagger**: `http://localhost:5xxx/swagger` (Development modunda)
- **Hangfire Dashboard**: `http://localhost:5xxx/hangfire`

### Varsayılan Kullanıcılar (Seed Data)

Uygulama ilk çalıştırıldığında otomatik olarak oluşturulur:

| Rol | E-posta | Şifre |
|-----|---------|-------|
| Admin | `admin@maintenance.local` | `Admin123!` |
| ShopOwner | `shop@maintenance.local` | `Shop123!` |

---

## 📡 API Referansı / API Reference

Tüm endpoint'ler JWT token gerektirir (`/api/auth/login` hariç).

### 🔑 Authentication

| Metod | Endpoint | Açıklama |
|-------|----------|----------|
| `POST` | `/api/auth/login` | Kullanıcı girişi, JWT token alır |
| `POST` | `/api/auth/token` | Legacy token endpoint |

### 👥 Users

| Metod | Endpoint | Açıklama |
|-------|----------|----------|
| `GET` | `/api/users?role=` | Kullanıcı listesi (rol filtresi) |
| `GET` | `/api/users/{id}` | Kullanıcı detayı |
| `POST` | `/api/users` | Yeni kullanıcı oluştur |
| `PUT` | `/api/users/{id}` | Kullanıcı güncelle |
| `PUT` | `/api/users/{id}/password` | Şifre değiştir |
| `PATCH` | `/api/users/{id}/toggle-active` | Aktif/pasif durumu değiştir |
| `DELETE` | `/api/users/{id}` | Kullanıcı sil |

### 🏢 Customers

| Metod | Endpoint | Açıklama |
|-------|----------|----------|
| `GET` | `/api/customers?search=` | Müşteri listesi (arama) |
| `GET` | `/api/customers/{id}` | Müşteri detayı |
| `POST` | `/api/customers` | Müşteri oluştur |
| `PUT` | `/api/customers/{id}` | Müşteri güncelle |
| `DELETE` | `/api/customers/{id}` | Müşteri sil |

### 📱 Devices

| Metod | Endpoint | Açıklama |
|-------|----------|----------|
| `GET` | `/api/devices?customerId=` | Cihaz listesi |
| `GET` | `/api/devices/{id}` | Cihaz detayı |
| `POST` | `/api/customers/{customerId}/devices` | Cihaz ekle |
| `PUT` | `/api/devices/{id}` | Cihaz güncelle |
| `DELETE` | `/api/devices/{id}` | Cihaz sil |

### 🔧 Maintenance (Legacy)

| Metod | Endpoint | Açıklama |
|-------|----------|----------|
| `POST` | `/api/devices/{deviceId}/mark-maintenance-done` | Bakım yapıldı işaretle |
| `POST` | `/api/devices/{deviceId}/complete-maintenance` | Bakım tamamla (faturalandırma ile) |
| `GET` | `/api/maintenance?customerId=&deviceId=&from=&to=` | Bakım kayıtları |

### 📋 Tasks (Görev İş Akışı)

| Metod | Endpoint | Açıklama |
|-------|----------|----------|
| `GET` | `/api/tasks?status=` | Görev listesi (durum filtresi) |
| `GET` | `/api/tasks/{id}` | Görev detayı |
| `POST` | `/api/tasks` | Yeni görev oluştur |
| `POST` | `/api/tasks/{id}/assign` | Teknisyen ata |
| `POST` | `/api/tasks/{id}/complete` | Görevi tamamla |
| `POST` | `/api/tasks/{id}/cancel` | Görevi iptal et |
| `POST` | `/api/tasks/clear-completed` | Tamamlanan görevleri temizle |

### 📊 Reports & Dashboard

| Metod | Endpoint | Açıklama |
|-------|----------|----------|
| `GET` | `/api/dashboard/summary?year=&month=` | Dashboard KPI metrikleri |
| `GET` | `/api/reports/monthly-profit?year=&month=` | Aylık kâr/zarar raporu |

### 🔔 Notifications

| Metod | Endpoint | Açıklama |
|-------|----------|----------|
| `GET` | `/api/notifications/logs?from=&to=` | Bildirim logları |
| `POST` | `/api/notifications/trigger-scan` | Manuel bildirim taraması |

### 💰 Service Orders (Legacy)

| Metod | Endpoint | Açıklama |
|-------|----------|----------|
| `POST` | `/api/service-orders` | İş emri oluştur |
| `GET` | `/api/service-orders?from=&to=` | İş emri listesi |

---

## 👥 Rol Sistemi / Role System

Sistem üç temel role sahiptir:

### 🔴 Admin (Yönetici)
- Tüm sistem verilerine tam erişim
- Kullanıcı yönetimi (oluşturma, düzenleme, silme, rol değiştirme)
- Tüm işletme sahipleri bazında finansal raporlar
- Sistem yapılandırma ve izleme

### 🔵 ShopOwner (İşletme Sahibi)
- Kendi müşteri ve cihaz havuzunu yönetir
- Kendi teknisyenlerini oluşturur ve yönetir
- Görev oluşturma, teknisyen atama, bakım planlama
- Kendi işletmesinin finansal raporlarını görüntüler
- Dashboard KPI metrikleri

### 🟢 Technician (Teknisyen)
- Kendisine atanan görevleri görüntüler
- Görevleri tamamlayabilir (maliyet ve açıklama ekleyerek)
- Sadece kendi görev listesine erişim

---

## 📁 Proje Yapısı / Project Structure

```
MaintenanceAutomation/
│
├── MaintenanceAutomation.Domain/
│   ├── Entities/
│   │   ├── AppUser.cs              # Kullanıcı entity'si (rol, uzmanlık)
│   │   ├── Company.cs              # Şirket entity'si
│   │   ├── Customer.cs             # Müşteri (şifreli e-posta/telefon)
│   │   ├── Device.cs               # Cihaz (bakım periyodu hesaplaması)
│   │   ├── ElevatorDetail.cs       # Asansör özel alanları
│   │   ├── BoilerDetail.cs         # Kombi özel alanları
│   │   ├── WaterPurifierDetail.cs  # Su arıtma özel alanları
│   │   ├── MaintenanceRecord.cs    # Bakım kaydı (görev + finans)
│   │   ├── MaintenanceCostItem.cs  # Maliyet kalemleri
│   │   ├── ServiceOrder.cs         # İş emri (legacy)
│   │   └── NotificationLog.cs      # Bildirim logları
│   └── Enums/
│       ├── UserRole.cs             # Admin, ShopOwner, Technician
│       ├── DeviceCategory.cs       # Elevator, Boiler, WaterPurifier
│       └── MaintenanceStatus.cs    # Planned, Assigned, Completed, ...
│
├── MaintenanceAutomation.Application/
│   ├── Features/
│   │   ├── Auth/Commands/          # Login
│   │   ├── Customers/              # CRUD Commands & Queries
│   │   ├── Devices/                # CRUD Commands & Queries
│   │   ├── Maintenance/            # Legacy Maintenance
│   │   ├── MaintenanceTasks/       # Task Workflow (CQRS)
│   │   ├── Dashboard/              # Dashboard Aggregation
│   │   ├── ServiceOrders/          # Legacy Financial
│   │   ├── Notifications/          # Notification Queries
│   │   └── Users/                  # User Management
│   ├── DTOs/                       # Data Transfer Objects
│   ├── Interfaces/                 # Repository & Service contracts
│   └── Common/                     # Validation Pipeline
│
├── MaintenanceAutomation.Infrastructure/
│   ├── Persistence/                # AppDbContext, Repositories
│   ├── Config/                     # EF Core Configurations
│   ├── Services/                   # JWT, AES, Email, RabbitMQ, ...
│   ├── Jobs/                       # Hangfire Daily Scan
│   ├── Messaging/                  # RabbitMQ Email Consumer
│   └── Migrations/                 # Database Migrations
│
├── MaintenanceAutomation.WebApi/
│   ├── Controllers/                # 8 REST API Controllers
│   ├── wwwroot/                    # Static Frontend (Production)
│   └── Program.cs                  # App Configuration & Bootstrap
│
├── MaintenanceAutomation.Tests/    # Unit Tests
└── docker-compose.yml              # RabbitMQ Container
```

---

## 🧪 Testleri Çalıştırma / Running Tests

```bash
dotnet test MaintenanceAutomation.Tests
```

---

## 📄 Lisans / License

Bu proje eğitim ve sunum amaçlı geliştirilmiştir.

---

<p align="center">
  <sub>Built with ❤️ using .NET 8 & Clean Architecture</sub>
</p>
