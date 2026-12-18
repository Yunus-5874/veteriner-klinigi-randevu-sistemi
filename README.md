# VetClinicSystem aşı takibi ve bildirimler

Bu ekleme, önceki ASP.NET Core MVC / EF Core / SQL Server
ve Identity kodlarına göre hazırlanmıştır.

Bildirimler uygulama içindedir.
E-posta veya SMS gönderimi yapılandırılmaz.

## Dosyalar

ZIP içindeki Controllers, Data, Models, Services, Views
ve Program.cs dosyalarını, .csproj dosyasının bulunduğu
proje klasörüne aynı yolları koruyarak yerleştirin.

Var olan Program.cs, ApplicationDbContext.cs,
ExaminationsController.cs ve _Layout.cshtml dosyalarının
tam sürümleri pakettedir.

Kendi eklemelerinizi kaybetmemek için değiştirmeden önce
karşılaştırın. Aynı sınıftan iki tane oluşturmayın.

Paket, önceki projedeki Appointment.ExaminationNotes
ve Appointment.ExaminedAtUtc alanlarını,
VaccineRecord.Pet, VaccineName, AdministeredOn
ve NextDueDate alanlarını, Pet.OwnerUserId ilişkisini
ve mevcut servisleri kullanır.

Alanların sizde farklı olması halinde kodu uyarlamak gerekir.

SQL sorgusu önceki migration'daki
VaccineRecords ve Pets tablo adlarına dayanır.

## Kurulum

1. Shift+F5 ile uygulamayı durdurun.
   Proje ve veritabanı yedeği alın.

2. Dosyaları kopyalayın.
   Önceden değişmiş dosyaları karşılaştırıp
   kendi değişikliklerinizi koruyun.

3. Ctrl+Shift+B ile derleyin.
   Paket Yöneticisi Konsolu'nda varsayılan projenin
   VetClinicSystem olduğunu kontrol edin.

4. Get-Migration ile mevcut migration'ları kontrol edin.
   UserNotifications tablosunu oluşturan bir migration
   henüz yoksa Add-Migration AddUserNotifications çalıştırın.

5. Oluşan migration'ın Up metodunu inceleyin.
   Beklenen yeni tablo UserNotifications,
   ilişkisi ve indeksleridir.

   Beklenmeyen silme veya başka şema değişiklikleri varsa
   uygulamadan önce inceleyin.

   Önceki muayene alanları da henüz migration'a
   eklenmediyse bunlar da görünebilir.

   Aynı değişiklik için ikinci migration oluşturmayın.

6. Bekleyen migration'ları inceledikten sonra
   Update-Database çalıştırın.

   Get-Migration ile Applied=True olduğunu doğrulayın.

7. F5 ile başlatın.

   Veritabanı henüz güncellenmediyse arka plan görevi
   hata günlüğü yazabilir.

## Davranış

- Aşı Takibim yalnızca oturum açan kişinin
  hayvanlarının kayıtlarını gösterir.

- Sonraki doz tarihi yarın olan son aşı kaydı için
  bildirim oluşturulur.

  Görev başlangıçta ve her 5 dakikada bir kontrol eder.

  Uygulama ancak doz günü açılırsa
  aynı gün telafi bildirimi oluşturulur.

- Takvim günü hesabı Europe/Istanbul saat dilimine göredir.
  Bu kural tam 24 saat öncesi garantisi vermez.

- Aynı hayvanda aynı aşı adıyla daha yeni uygulanmış
  doz kaydı varsa eski doz için hatırlatma üretilmez.

  Adların tutarlı girilmesi gerekir.

- Aynı kayıt, tarih ve sahip için yinelenen
  bildirim oluşturulmaz.

  Tarih değişirse yeni tarih için yeniden
  bildirim oluşabilir.

  Önceki bildirimler geçmişte kalır.

- Sonraki doz tarihi boşsa hatırlatma oluşturulmaz.

  Uygulama kapalıyken görev çalışmaz.

  Doz günü de kapalı kalırsa o doz için
  otomatik bildirim oluşturulmaz.

- Veteriner onaylı kendi randevusunu muayene notuyla
  tamamladığında not ve hayvan sahibinin bildirimi
  aynı veritabanı işlemi içinde kaydedilir.

  Daha önce tamamlanmış randevular
  geriye dönük bildirilmez.

- Bildirimlerim yalnızca oturum açan kişinin
  bildirimlerini gösterir.

  Okundu olarak işaretleme de sahiplik kontrolü yapar.

## Test

1. Müşteri hesabında bir hayvan ve yarın için
   sonraki doz tarihi olan bir aşı kaydı oluşturun.

   Uygulama açıkken en fazla yaklaşık 5 dakika
   bekleyip Bildirimlerim sayfasını yenileyin.

   Aşı Takibim sayfasında tarihi de kontrol edin.

2. Görev tekrar çalıştığında aynı bildirimin
   çoğalmadığını doğrulayın.

3. Adminin onayladığı bir randevu için atanmış
   veteriner hesabıyla Muayenelerim sayfasından
   yeni not kaydedin.

4. Hayvan sahibinin hesabına geçin ve
   Bildirimlerim sayfasında notu kontrol edin.

   Farklı bir müşteri hesabı bu bildirimi
   görmemelidir.

5. Uygulama ve SQL Server ile gerçek derleme/
   çalışma testi kendi ortamınızda yapılmalıdır.
