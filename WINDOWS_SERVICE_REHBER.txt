# Windows Service Deployment Rehberi

Nebim-Ulutrans entegrasyonunu Windows Service olarak kurma ve yönetme rehberi.

## Gereksinimler

- Windows Server veya Windows 10/11
- .NET 8.0 Runtime
- Administrator yetkileri

## Service Kurulumu

### 1. Uygulamayı Derleyin

```powershell
cd C:\Users\nebimadmin\Desktop\ulutransIntegrationWin
dotnet publish -c Release -o C:\NebimService
```

### 2. Service'i Kurun

Administrator olarak PowerShell açın:

```powershell
cd C:\NebimService
.\NebimToUlustransIntegrator.exe install
```

✅ **Başarı mesajı:** "The NebimIntegrationService service has been installed."

### 3. Service'i Başlatın

```powershell
.\NebimToUlustransIntegrator.exe start
```

veya Windows Services yöneticisinden:

```powershell
services.msc
```

"Nebim-Ulutrans Integration Service" bulun ve başlatın.

## Service Yönetimi

### Service Durumunu Kontrol Etme

```powershell
Get-Service NebimIntegrationService
```

### Service'i Durdurma

```powershell
.\NebimToUlustransIntegrator.exe stop
```

veya:

```powershell
Stop-Service NebimIntegrationService
```

### Service'i Yeniden Başlatma

```powershell
Restart-Service NebimIntegrationService
```

### Service'i Kaldırma

```powershell
.\NebimToUlustransIntegrator.exe uninstall
```

## Yapılandırma

### Zamanlayıcı Aralığını Değiştirme

`NebimIntegrationService.cs` dosyasında:

```csharp
// 10 dakika yerine istediğiniz süre (dakika cinsinden)
service.ConstructUsing(name => new NebimIntegrationService(intervalMinutes: 10));
```

### Veri Zaman Aralıkları

`secrets.json` dosyasında:

```json
{
  "LastNHours": 1,    // Sipariş verileri için (saat)
  "LastNDays": 1,      // Master veriler için (gün)
  "WarehouseCodes": "5"
}
```

## Log Dosyaları

Service logları burada saklanır:

```
C:\NebimService\Logs\integration_YYYYMMDD.log
```

Windows Event Viewer'da da görebilirsiniz:
- Windows Logs → Application
- Source: NebimIntegrationService

## Otomatik Restart

Service aşağıdaki durumlarda otomatik olarak yeniden başlar:

1. İlk başarısızlık: 1 dakika sonra
2. İkinci başarısızlık: 5 dakika sonra
3. Üçüncü başarısızlık: 10 dakika sonra

Her 24 saatte bir restart sayacı sıfırlanır.

## Sorun Giderme

### Service Başlamıyor

1. Log dosyasını kontrol edin:
   ```powershell
   Get-Content C:\NebimService\Logs\integration_*.log -Tail 50
   ```

2. Event Viewer'ı kontrol edin:
   ```powershell
   Get-EventLog -LogName Application -Source NebimIntegrationService -Newest 10
   ```

3. Manuel çalıştırarak test edin:
   ```powershell
   .\NebimToUlustransIntegrator.exe run
   ```

### Veritabanı Bağlantı Hatası

`secrets.json` dosyasındaki veritabanı bilgilerini kontrol edin.

### API Hatası

`secrets.json` dosyasındaki API credentials'ları kontrol edin.

## Mevcut Windows Forms Uygulaması

Windows Forms UI hâlâ çalışır:

```powershell
# UI modunda çalıştır (varsayılan)
.\NebimToUlustransIntegrator.exe

# Manuel tek seferlik çalıştırma
.\NebimToUlustransIntegrator.exe -auto
```

## Performans İzleme

Service çalışırken performansı izlemek için:

```powershell
# CPU ve Memory kullanımı
Get-Process -Name NebimToUlustransIntegrator | Select-Object CPU, WorkingSet64

# Service durumu
Get-Service NebimIntegrationService | Format-List *
```

## Güncelleme

1. Service'i durdurun
2. Yeni dosyaları kopyalayın
3. Service'i başlatın

```powershell
Stop-Service NebimIntegrationService
# Dosyaları kopyalayın
Start-Service NebimIntegrationService
```

## Güvenlik

- Service **LocalSystem** hesabıyla çalışır
- Üretim ortamında daha kısıtlı bir hesap kullanmayı düşünün
- `secrets.json` dosyasının izinlerini kısıtlayın

```powershell
icacls "C:\NebimService\secrets.json" /inheritance:r /grant:r "SYSTEM:F" "Administrators:F"
```
