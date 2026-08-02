# 📚 Kurs Kayıt Sistemi / Course Registration System

![NET Core](https://img.shields.io/badge/.NET%20Core-8.0-512BD4?style=for-the-badge&logo=dotnet)
![Entity Framework Core](https://img.shields.io/badge/Entity%20Framework%20Core-EF%208-512BD4?style=for-the-badge)
![SQL Server](https://img.shields.io/badge/MS%20SQL%20Server-LocalDB-CC292B?style=for-the-badge&logo=microsoftsqlserver)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3-7952B3?style=for-the-badge&logo=bootstrap)

---

## 🇹🇷 Türkçe

### 📌 Proje Hakkında
Bu proje, bir eğitim kurumundaki kurs kayıt süreçlerini dijitalleştirmek amacıyla geliştirilmiş ASP.NET Core MVC tabanlı bir otomasyon sistemidir. Öğrencilerin aktif kursları inceleyerek başvuru yapmasını, sistemin kontenjan takibini anlık yürütmesini ve yöneticilerin (admin) tüm eğitmen, kurs ve başvuruları merkezi bir panelden yönetmesini sağlar.

### ✨ Öne Çıkan Özellikler
* **Kurs & Eğitmen Yönetimi:** Kurs ekleme, güncelleme, silme ve eğitmen atama.
* **Dinamik Kontenjan Takibi:** Kontenjanı dolan kursların otomatik olarak başvuruya kapanması.
* **Mükerrer Kayıt Engeli:** Bir öğrencinin aynı kursa birden fazla kez kaydolmasının önlenmesi.
* **Gelişmiş Filtreleme ve Arama:** Öğrenci numarası, kurs adı veya eğitmene göre anlık filtreleme.
* **Sayfalama (Pagination):** Yoğun veri akışında performanslı listeleme (15 kayıt/sayfa).
* **Güvenlik & Doğrulama:** Client ve Server taraflı veri doğrulama (Validation) ve işlem onay pencereleri.

### 🔑 Yönetici (Admin) Giriş Bilgileri
Sistemin admin/yönetici paneline erişmek için öğrenci giriş ekranında aşağıdaki bilgileri kullanabilirsiniz:
* **Kullanıcı Adı:** `admin`
* **Şifre:** `1234`

### 🛠️ Kullanılan Teknolojiler
* **Backend:** C#, ASP.NET Core MVC (.NET 8)
* **Veritabanı & ORM:** MS SQL Server (LocalDB), Entity Framework Core (Code-First)
* **Frontend:** HTML5, CSS3, JavaScript, Bootstrap 5

### 🚀 Kurulum Adımları
1. Projeyi bilgisayarınıza klonlayın:
   ```bash
   git clone [https://github.com/kullanici-adiniz/KursKayitSistemi.git](https://github.com/kullanici-adiniz/KursKayitSistemi.git)
   cd KursKayitSistemi


## ENG English

📌 About The Project
This project is an ASP.NET Core MVC-based web application designed to digitize course registration processes for educational institutes. It enables students to view active courses and register, while automatically tracking available quotas and providing admins with a centralized management panel for instructors, courses, and applications.

✨ Key Features
Course & Instructor Management: Full CRUD operations for courses and instructors.

Dynamic Capacity Tracking: Automatically closes registrations when course quotas are filled.

Duplicate Registration Prevention: Prevents students from registering for the same course multiple times.

Advanced Filtering & Search: Search and filter by student ID, course name, or instructor.

Pagination: Smooth and performant data listing (15 records per page).

Validation & Security: Server/Client-side data validations and confirmation dialogs.

🔑 Admin Credentials
To access the admin panel, use the following credentials on the student login page:

Username: admin

Password: 1234

🛠️ Tech Stack
Backend: C#, ASP.NET Core MVC (.NET 8)

Database & ORM: MS SQL Server (LocalDB), Entity Framework Core (Code-First)

Frontend: HTML5, CSS3, JavaScript, Bootstrap 5
