# 🚗 TEKER — Araç Kiralama Yönetim Sistemi

**TEKER**, C# ve **AvaloniaUI** (.NET 10) kullanılarak geliştirilmiş, çapraz platform (macOS, Windows, Linux) destekli ve **SQLite** veritabanı ile çalışan kapsamlı bir masaüstü **Araç Kiralama Yönetim Sistemi** uygulamasıdır.

Müşteri, personel ve yönetici rollerine özel arayüzleri sayesinde araç listeleme, rezervasyon/kiralama oluşturma, şube bazlı teslim alma–iade takibi, gecikme uyarıları ve filo yönetimi tek bir uygulama üzerinden yürütülür.

---

## 📌 İçindekiler

- [Öne Çıkan Özellikler](#-öne-çıkan-özellikler)
- [Kullanılan Teknolojiler ve Mimari](#-kullanılan-teknolojiler-ve-mimari)
- [Proje Klasör Yapısı](#-proje-klasör-yapısı)
- [Kurulum ve Çalıştırma](#-kurulum-ve-çalıştırma)
- [Kullanıcı Rolleri ve İş Akışı](#-kullanıcı-rolleri-ve-iş-akışı)
- [Veritabanı Yapısı](#-veritabanı-yapısı)
- [Katkıda Bulunma](#-katkıda-bulunma)
- [Geliştiriciler](#-geliştiriciler)

---

## ✨ Öne Çıkan Özellikler

- **Rol Tabanlı Giriş ve Yetkilendirme (Auth):** Müşteri, Personel ve Yönetici (Admin) rolleri için ayrı arayüzler ve güvenli giriş/kayıt akışı.
- **Araç Filosu Yönetimi:** Araç ekleme, güncelleme, görsel yükleme (`PathToBitmapConverter` ile yerel görsel önizleme) ve durum takibi.
- **Kiralama ve Rezervasyon İşlemleri:**
  - Teslim alma ve iade şubelerinin (pickup/dropoff branches) seçimi ve veritabanında kaydı.
  - Başlangıç ve bitiş tarih/saat takibi.
  - İade süresi geçen kiralamalar için **gecikme uyarıları** ve **durum rozetleri (status badges)**.
- **Şube ve Süreç Kontrolü:** Personel ve yönetici panellerinde aktif kiralamaların, araç müsaitliklerinin ve teslim/iade durumlarının anlık görüntülenmesi.
- **Modern ve Minimalist Arayüz:** AvaloniaUI ve CommunityToolkit.Mvvm ile MVVM (Model-View-ViewModel) mimarisine uygun, temiz ve duyarlı masaüstü arayüzü.
- **Hafif ve Taşınabilir Veritabanı:** Harici bir veritabanı sunucusu kurulumu gerektirmeden yerel **SQLite** (`arac_kiralama.db`) üzerinde çalışma.

---

## 🛠️ Kullanılan Teknolojiler ve Mimari

| Katman | Teknoloji / Kütüphane |
| :--- | :--- |
| **Dil & Platform** | C# / .NET 10.0 |
| **Arayüz (UI)** | AvaloniaUI (Fluent Theme, Cross-Platform) |
| **Mimari Desen** | MVVM (`CommunityToolkit.Mvvm`) |
| **Veritabanı** | SQLite (`Microsoft.Data.Sqlite`) |
| **Görsel & Dönüştürücü** | `Avalonia.Skia` & özel `PathToBitmapConverter` |
| **Sürüm Kontrolü** | Git & GitHub |

---

## 📂 Proje Klasör Yapısı

```text
AracKiralamaYonetimSistemi/
├── Assets/                          # Uygulama ikonları ve statik varlıklar
├── Converters/                      # XAML veri dönüştürücüleri
│   └── PathToBitmapConverter.cs     # Dosya yolundan görsel (Bitmap) dönüştürme
├── Data/
│   └── DatabaseService.cs           # SQLite bağlantı ve tablo/sorgu yönetimi
├── Models/
│   └── AppModels.cs                 # Kullanıcı, Araç, Kiralama vb. veri modelleri
├── Services/
│   └── RentalService.cs             # Kiralama, teslim, iade ve iş mantığı servisi
├── ViewModels/
│   ├── AdminViewModel.cs            # Yönetici paneli iş mantığı
│   ├── AuthViewModel.cs             # Giriş ve kayıt ekranı iş mantığı
│   ├── CustomerViewModel.cs         # Müşteri paneli iş mantığı
│   ├── MainViewModel.cs             # Ana navigasyon ve oturum yönetimi
│   ├── StaffViewModel.cs            # Personel paneli iş mantığı
│   └── ViewModelBase.cs             # Temel ViewModel sınıfı
├── Views/
│   ├── AdminView.axaml(.cs)         # Yönetici arayüzü
│   ├── AuthView.axaml(.cs)          # Giriş / Kayıt arayüzü
│   ├── CustomerView.axaml(.cs)      # Müşteri arayüzü
│   ├── MainWindow.axaml(.cs)        # Ana pencere kabuğu
│   └── StaffView.axaml(.cs)         # Personel arayüzü
├── App.axaml(.cs)                   # Uygulama başlangıç ve tema tanımları
├── AracKiralamaYonetimSistemi.csproj
├── Program.cs                       # Giriş noktası (entry point)
├── ViewLocator.cs                   # ViewModel -> View eşleştiricisi
└── .gitignore                       # Derleme (bin/, obj/) ve .db hariç tutma
```

---

## 🚀 Kurulum ve Çalıştırma

### Gereksinimler

- **.NET 10.0 SDK** ([indirmek için](https://dotnet.microsoft.com/download))
- **Git**

### Adımlar

1. **Depoyu bilgisayarınıza klonlayın:**
   ```bash
   git clone [https://github.com/seliavci/AracKiralamaYonetimSistemi.git](https://github.com/seliavci/AracKiralamaYonetimSistemi.git)
   cd AracKiralamaYonetimSistemi
   ```

2. **Bağımlılıkları geri yükleyin ve projeyi derleyin:**
   ```bash
   dotnet restore
   dotnet build
   ```

3. **Uygulamayı çalıştırın:**
   ```bash
   dotnet run
   ```

> **Not:** İlk çalıştırmada SQLite veritabanı dosyası (`arac_kiralama.db`) `DatabaseService` tarafından otomatik olarak oluşturulur ve yerel derleme klasöründe saklanır.

---

## 👥 Kullanıcı Rolleri ve İş Akışı

1. **Müşteri (`CustomerView`)**
   - Mevcut araçları inceleyebilir.
   - Teslim alma ve iade şubelerini/tarihlerini belirleyerek kiralama talebi oluşturabilir.
   - Kendi aktif ve geçmiş kiralamalarını, durum rozetlerini ve gecikme uyarılarını takip edebilir.

2. **Personel (`StaffView`)**
   - Müşteri kiralama işlemlerini, teslim alma ve iade süreçlerini yönetebilir.
   - Geciken iadeleri ve araç durumlarını kontrol edebilir.

3. **Yönetici (`AdminView`)**
   - Filoya yeni araç ekleyebilir, mevcut araç bilgilerini ve görsellerini düzenleyebilir.
   - Tüm kiralama hareketlerini ve sistem genelini yönetebilir.

---

## 🗄️ Veritabanı Yapısı

Uygulama yerel **SQLite** veritabanı kullanır (`Data/DatabaseService.cs`). `.gitignore` dosyası sayesinde çalışma zamanı veritabanı dosyaları (`*.db`, `*.db-shm`, `*.db-wal`) ve derleme çıktıları (`bin/`, `obj/`) depoya gönderilmez.

Temel veri yapıları `Models/AppModels.cs` içinde tanımlanır ve `Services/RentalService.cs` katmanı aracılığıyla yönetilir.

---

## 🤝 Katkıda Bulunma

Bu depo ortak proje olarak geliştirilmektedir. Değişiklik yapmadan önce her zaman güncel sürümü çekmeniz önerilir:

```bash
git pull origin main
```

Değişikliklerinizi kaydetmek ve paylaşmak için:

```bash
git add .
git commit -m "Yapilan degisikligin kisa aciklamasi"
git push origin main
```

> **İpucu:** Büyük özellik değişiklikleri veya denemeler için ayrı bir dal (*branch*) oluşturup *Pull Request (PR)* açmanız çakışmaları önler.

---

## 👩‍💻 Geliştiriciler

- **Selin Avcı** — [@seliavci](https://github.com/seliavci)
- **Berke Alptekin** — [@BerkeAlptekin](https://github.com/BerkeAlptekin)
