
VetClinicSystem — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

  • Öğrenci | Yunus Emre Yılmaz
  • Öğrenci numarası | G211210044
  • Ders grubu | 2-A
  • GitHub | veteriner-klinigi-randevu-sistemi (https://github.com/Yunus-5874/veteriner-klinigi-randevu-sistemi)

İçindekiler
<img width="637" height="350" alt="randevu oluştur" src="https://github.com/user-attachments/assets/9718ce74-2f8e-4656-8677-f2c23ff8cae0" />

1. Projenin amacı
2. Teknolojiler
3. Kullanıcı rolleri
4. İş akışları
5. Veritabanı modeli
6. REST API
7. MCP entegrasyonu
8. Test sonuçları
9. Yerel çalıştırma
10. Kodda önemli noktalar

1. Projenin amacı

VetClinicSystem, bir veteriner kliniğinin hizmetlerini, hekimlerin çalışma saatlerini, evcil hayvan kayıtlarını ve randevularını yönetmek için geliştirilmiş bir web uygulamasıdır. Muayene notları ve aşı takibi aynı sistemde tutulur. Üyeler kendi hayvanları için randevu alabilir ve aşı takibi başlatabilir. Veterinerler kendilerine atanan takip taleplerini değerlendirir ve aşı dozlarını planlar.

Uygulama tek klinik üzerinden çalışır. Web arayüzüne ek olarak REST API ve MCP sunucusu, uygun saatleri sorgulama, aşı geçmişini görüntüleme ve randevu oluşturma işlemlerini sunar.

2. Teknolojiler

  • ASP.NET Core MVC, C#, Razor | Denetleyiciler, modeller ve web görünümleri
  • .NET 10 | Uygulamanın hedef çalışma ortamı
  • Entity Framework Core, LINQ, SQL Server | Veri erişimi, sorgular ve migration yönetimi
  • ASP.NET Core Identity | Üyelik, oturum ve rol denetimi
  • Bootstrap 5, HTML, CSS, JavaScript, jQuery | Arayüz, etkileşim ve istemci tarafı doğrulama
  • ModelContextProtocol.AspNetCore | HTTP üzerinden MCP araçlarının sunulması

3. Kullanıcı rolleri

  • Admin | Klinik ve çalışma saatlerini, hizmetleri, veterinerleri ve hizmet atamalarını yönetir. Randevuları onaylar veya reddeder. Aşı işlemlerini görüntüler.
  • Veterinarian | Kendisine atanmış randevular için muayene notu girer. Aşı takip taleplerini değerlendirir, dozları planlar ve uygulama durumunu kaydeder.
  • Member | Kendi hayvanlarını ve randevularını yönetir. Aşı takibi için veteriner seçer ve bildirimlerini görüntüler.

Randevu onayı bu sürümde admin rolüne verilmiştir. Ödev yönergesinde veterinerin kendi randevularını da onaylaması beklenir. Bu projede tercih edilen admin onayı sunumda açıklanmalıdır. Veterinerin aşı takip talebini onaylaması ayrı bir işlemdir.

Yönetim ekranı

Geliştirme sırasında alınan görüntüde veteriner ekleme formu yer alır.

[Görsel: Veteriner ekleme formu | docs/screenshots/veteriner-ekleme-formu.webp]

4. İş akışları

Randevu

1. Üye hayvanını, hizmeti, veterineri ve tarihi seçer.
2. Sistem hayvanın üyeye ait olup olmadığını, hizmetin ve veterinerin etkinliğini, hizmet atamasını ve çalışma saatlerini kontrol eder.
3. Hizmet süresi dikkate alınarak aynı veteriner veya hayvan için bekleyen ve onaylı randevularla çakışma aranır.
4. Uygun randevu bekliyor durumunda kaydedilir. Hizmetin o andaki süresi ve ücreti randevuda saklanır.
5. Admin randevuyu onaylar veya reddeder. Atanmış veteriner muayene notunu girerek randevuyu tamamlayabilir.

AppointmentBookingService randevu kurallarını uygular. Çakışma kontrolü ve kayıt, SQL Server üzerinde serializable işlem içinde yürütülür. Klinik ve veteriner saatlerini değerlendirmek için VeterinarianScheduleService kullanılır.

Aşı takibi ve bildirim

Üye bir veteriner seçerek takip talebi gönderir. Seçilen veteriner talebi onayladıktan sonra aşı adı ve doz tarihlerini planlar. Uygulanan dozun durumu kaydedilir. Aynı adlı dozlar için yeni planlarda en az 24 saat aralık aranır. Eski, yalnızca tarih içeren kayıtlarda aynı takvim günü kontrol edilir.

VaccineReminderWorker, uygulama çalışırken planlanan dozları yaklaşık dakikada bir kontrol eder. Doz zamanı gelecek 12 saatlik aralığa girdiğinde üyeye uygulama içi bildirim oluşturulur. Tekrarlanan kontroller için bildirim anahtarı kullanılır. Uygulama kapalıysa arka plan görevi çalışmaz.

Doğrulama ve erişim

Formlarda veri açıklamaları ve denetleyicilerin model durumu kontrolleri kullanılır. Örneğin hayvan ağırlığı için aralık, hizmet için süre ve ücret sınırları tanımlıdır. İlgili formlarda jQuery doğrulama betikleri istemci tarafı geri bildirim sağlar. Sunucu kendi kontrollerini de uygular.

Üye sorguları giriş yapan kullanıcının kimliğiyle sınırlandırılır. Rol gerektiren denetleyiciler yetkilendirme kullanır. REST ve MCP erişiminde üye için oluşturulan süreli Bearer anahtarı gerekir. Anahtarlar rapora veya depoya eklenmemelidir.

5. Veritabanı modeli

Aşağıdaki ER diyagramı temel varlıkları ve ilişkilerini gösterir. Identity kullanıcı ve rol tablolarının tümü diyagramda ayrıntılandırılmamıştır.

Temel ilişkiler
  IDENTITY_USER — PET (bire çok)
  IDENTITY_USER — VETERINARIAN_PROFILE (bire sıfır veya bir)
  IDENTITY_USER — USER_NOTIFICATION (bire çok)
  CLINIC — CLINIC_WORKING_HOUR (bire çok)
  VETERINARIAN_PROFILE — VETERINARIAN_WORKING_HOUR (bire çok)
  VETERINARIAN_PROFILE — VETERINARIAN_SERVICE_ASSIGNMENT (bire çok)
  VETERINARY_SERVICE — VETERINARIAN_SERVICE_ASSIGNMENT (bire çok)
  PET — APPOINTMENT (bire çok)
  VETERINARY_SERVICE — APPOINTMENT (bire çok)
  VETERINARIAN_PROFILE — APPOINTMENT (bire çok)
  PET — VACCINE_RECORD (bire çok)
  PET — VACCINE_FOLLOW_UP (bire sıfır veya bir)
  VETERINARIAN_PROFILE — VACCINE_FOLLOW_UP (bire çok)
  VACCINE_FOLLOW_UP — VACCINE_PLAN_DOSE (bire çok)
  VETERINARIAN_PROFILE — VACCINE_PLAN_DOSE (bire çok)


- Pet hayvanın türünü, ırkını, doğum tarihini ve kilosunu içerir. OwnerUserId sahibi gösterir.
- VeterinarianProfile Identity hesabına bağlıdır. Hizmetler ile ilişkisi VeterinarianServiceAssignment üzerinden kurulur.
- Appointment hayvanı, hizmeti ve veterineri bağlar. Başlangıç, durum, rezervasyon anındaki süre ve ücret ile muayene notu bilgilerini taşır.
- VaccineFollowUp seçilen veteriner ve talep durumunu, VaccinePlanDose ise dozun tarihini ve durumunu tutar. Eski VaccineRecord kayıtları geçmiş olarak korunur.
- UserNotification alıcıyı, bildirim türünü ve okunma zamanını saklar.

6. REST API

REST uçları /api/clinic altında sunulur. Üye kimliği geçici Bearer erişim anahtarından alınır. API, veritabanı varlıkları yerine DTO biçiminde sonuç döndürür.

  • GET | /api/clinic/available-slots?serviceId=2&date=2026-12-21 | Hizmete ve tarihe göre uygun saatleri getirir.
  • GET | /api/clinic/pets/{petId}/vaccines | Üyenin kendi hayvanının aşı geçmişini ve planını getirir.
  • POST | /api/clinic/appointments | Kuralları sağlayan bekleyen randevuyu oluşturur.

Başarılı okumada 200, oluşturmada 201 döner. Geçersiz girdi 400, kimlik doğrulaması eksik istek 401, bulunamayan veya kullanıcıya ait olmayan kayıt 404, çakışma 409 ile karşılanır. Yetki politikası 403 yanıtı da verebilir.

REST isteği ve yanıtı

Örnek istek

    GET /api/clinic/pets/9/vaccines HTTP/1.1
    Authorization: Bearer <accessToken>


Yerel PowerShell testinde görülen durum kodu

    HTTP 200


Aşağıdaki ekran görüntüsü HTTP 200 sonucunu gösterir. Bu testin yanıt gövdesi görüntüde yer almamaktadır. Yerel kullanıcı yolu gizlenmiştir.

[Görsel: PowerShell ile aşı uç noktasından HTTP 200 yanıtı | docs/screenshots/rest-http-200.png]

DTO yanıtına örnek

    [
      {
        "vaccineName": "Kuduz",
        "administeredAtLocal": "2026-11-21T10:00:00",
        "nextDueAtLocal": null,
        "status": "Uygulandı"
      }
    ]


JSON içindeki aşı ve tarih gösterim amaçlıdır.

7. MCP entegrasyonu

MCP sunucusu /mcp yolunda Streamable HTTP ile sunulur. Üye erişim anahtarı Authorization: Bearer <accessToken> başlığıyla iletilir. Anahtar, uygulamadaki API ve MCP erişimi sayfasından oluşturulur.

  • uygun_saatler | serviceId, date | Hizmet ve tarihe göre uygun saatleri getirir.
  • asi_takvimi | petId | Üyenin hayvanına ait aşı geçmişini ve planını getirir.
  • randevu_olustur | petId, serviceId, veterinarianId, startAt | Bekleyen randevu oluşturur. Veri yazdığı için çağrı öncesinde kullanıcı onayı alınır.

MVC, REST ve MCP randevu oluşturmak için IAppointmentBookingService üzerinden aynı iş kurallarını kullanır. REST ve MCP aşı geçmişini PetVaccineHistoryService ile okur. Kullanıcı kimliği araç parametresi olarak alınmaz.

MCP Inspector araç listesi

[Görsel: MCP Inspector araç listesi | docs/screenshots/mcp-arac-listesi.webp]

7.1 Uygun saatleri sorgulama

Hizmet 2 ve 21.12.2026 tarihi için yapılan çağrı iki veterinerden toplam 64 saat aralığı döndürdü. İlk aralık 09.00–09.05 olarak görüldü.

[Görsel: uygun_saatler giriş ve yanıtı | docs/screenshots/mcp-uygun-saatler.webp]

7.2 Aşı takvimini sorgulama

petId değeri 9 ile yapılan çağrı aşı bilgilerini döndürdü. Görüntüde araç girdisi ve yanıtın bir bölümü görülür.

[Görsel: asi_takvimi giriş ve yanıtı | docs/screenshots/mcp-asi-takvimi.webp]

7.3 Randevu oluşturma

Çağrıda kullanılan parametreler

    {
      "petId": 9,
      "serviceId": 4,
      "veterinarianId": 12,
      "startAt": "2026-12-21T09:00"
    }


Araç yanıtının içeriği

    {"appointmentId":10,"status":"Pending"}


[Görsel: randevu_olustur giriş ve yanıtı | docs/screenshots/mcp-randevu-olustur.webp]

Randevunun uygulamada göründüğü ve admin tarafından onaylandığı bildirildi.

8. Test sonuçları

  • Üyenin kendi hayvanının aşı API'sini çağırması | HTTP 200 görüldü.
  • MCP ile uygun saatleri listeleme | İki veteriner ve 64 aralık döndü.
  • MCP ile aşı takvimini sorgulama | Yanıtın bir bölümü görüntülendi.
  • MCP ile randevu oluşturma | Randevu 10, Pending durumunda döndü.
  • Admin onayı | Randevunun admin ekranında onaylandığı bildirildi.
  • Hayvan adresine erişim denemesi | HTTP 404 görüldü. Sahip hesabıyla aynı adresin açılması ayrıca kontrol edilmelidir.

[Görsel: Hayvan adresine erişim denemesinde görülen 404 | docs/screenshots/sahiplik-404.webp]

Tek bir 404 yanıtı sahiplik denetimini kanıtlamaz. Farklı üyeyle erişim, randevu çakışması, çalışma saati ve 12 saatlik bildirim senaryoları için ek uçtan uca test yapılmalıdır. Bu rapor otomatik test sonuçları içermez.

9. Yerel çalıştırma

1. .NET 10 SDK, Visual Studio ve SQL Server veya LocalDB kurulu olmalıdır.
2. VetClinicSystem.slnx dosyasını açın ve NuGet paketlerini geri yükleyin.
3. DefaultConnection bağlantısını kendi SQL Server ortamınıza göre ayarlayın. Parolaları kaynak koduna eklemeyin.
4. Mevcut veritabanını yedekledikten sonra Package Manager Console içinde aşağıdaki komutu çalıştırın.

    Update-Database -Project VetClinicSystem -StartupProject VetClinicSystem -Context ApplicationDbContext


5. Geliştirme ortamında gerekiyorsa SeedAdminEmail ve SeedAdminPassword değerlerini yerel User Secrets ile yapılandırın. Var olan hesabın parolası bu ayarla değiştirilmez.
6. HTTPS profiliyle uygulamayı başlatın. Admin hesabıyla klinik saatlerini, hizmetleri, veterinerleri ve hizmet atamalarını tanımlayın.
7. Üye hesabını oluşturup e-posta doğrulamasını tamamlayın. API ve MCP testleri için üye hesabından geçici erişim anahtarı oluşturun.

10. Kodda önemli noktalar

  • Data/ApplicationDbContext.cs | Varlık ilişkileri, indeksler ve sütun yapılandırmaları
  • Services/AppointmentBookingService.cs | Sahiplik, uygunluk, çakışma ve kayıt işlemi
  • Services/VeterinarianScheduleService.cs | Klinik ve veteriner çalışma saatlerinin kontrolü
  • Controllers/ClinicApiController.cs | REST uçları ve HTTP yanıtları
  • Services/ClinicAssistantService.cs | REST ve MCP işlemleri için ortak servis
  • Mcp/ClinicMcpTools.cs | Üç MCP aracının tanımı
  • Services/VaccineReminderWorker.cs | Aşı hatırlatmalarının arka planda oluşturulması

Bağlantı parolaları ve erişim anahtarları depoya eklenmemelidir. Ekran görüntülerinde kişisel veriler kapatılmalıdır.

GÖRSELLER
Bu düz metin dosyasında görseller gömülü değildir. Görseller rapor ZIP paketinin docs/screenshots klasöründedir. GitHub teslimi için README.md ve görselleri birlikte kullanın.
