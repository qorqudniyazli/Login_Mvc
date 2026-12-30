# Login_Mvc

ASP.NET Core MVC (.NET 10) ilə qeydiyyat və giriş. Baza: PostgreSQL (EF Core + Npgsql).

![Qeydiyyat səhifəsi](docs/images/qeydiyyat.png)

Zəif və ya səhv şifrə simdən atılır, düzgün şifrədə sim halqaya çevrilib səhifəni açır.

| Səhv şifrə atılır | Düzgün şifrədə sim halqaya çevrilir |
| :---: | :---: |
| ![Səhv şifrə](docs/images/sehv-sifre.png) | ![Düzgün şifrə](docs/images/duzgun-sifre.png) |

## Lokalda işə salmaq

.NET 10 SDK və PostgreSQL lazımdır. Əmrləri `Login_Mvc.csproj` olan qovluqda yaz.

```
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=login_mvc;Username=ISTIFADECI;Password=SIFRE"
dotnet ef database update
dotnet run --launch-profile https
```

Bazanı hazır skriptlə də qurmaq olar: `powershell -NoExit -File scripts\setup-db.ps1` (`postgres` şifrəsini pəncərədə soruşur, qalanını özü edir).

`dotnet ef database update` bazanı (istifadəçinin icazəsi varsa) və cədvəlləri yaradır.
Connection string user-secrets-də, layihə qovluğundan kənarda saxlanılır və repo-ya düşmür.

## Serverdə

- `ConnectionStrings__Default`: connection string, mühit dəyişəni kimi.
- Tətbiq HTTPS tələb edir. HTTPS-i nginx kimi proxy qəbul edirsə, `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` yaz.
  Bu olmasa, formalar açılmır və IP limiti bütün istifadəçiləri bir ünvan sayır.
- Migration avtomatik işləmir. Yerləşdirmə zamanı `dotnet ef database update` və ya
  `dotnet ef migrations script --idempotent` ilə yaradılmış SQL-i işlət.

## Qaydalar

- **E-poçt:** `email_normalized` sütununu baza özü hesablayır, unikal indeks ondadır. `Ad@Misal.az` və `ad@misal.az` eyni hesabdır.
- **Şifrənin gücü:** ən azı 12 simvol, böyük hərf, rəqəm və xüsusi simvol. Boşluq olmur, çox tanış şifrələr rədd olunur.
  Qayda `Services/PasswordStrength.cs` və `wwwroot/js/mizrab.js` (`rate()`) fayllarında eynidir, birlikdə dəyişdirilməlidir.
- **Cəhd limiti:** bir e-poçta 5 səhv cəhddən sonra 15 dəqiqə blok. Əlavə olaraq bir IP-dən dəqiqədə 30 sorğu.
  Rəqəmlər `appsettings.json` faylında, `LoginLimits` bölməsindədir.

## Skript üçün cavablar

`POST /Account/Login` və `POST /Account/Register`: sahələr `Email`, `Password`, `__RequestVerificationToken`
(girişdə istəyə görə `ReturnUrl`). `Accept: application/json` göndərilsə, cavab JSON olur; göndərilməsə, adi səhifə.

| `outcome` | HTTP | Nə vaxt |
|---|---|---|
| `success` | 200 | `redirectUrl` ünvanına keç |
| `weakPassword` | 400 | yalnız qeydiyyatda |
| `wrongPassword` | 401 | e-poçt və ya şifrə səhvdir; `attemptsLeft` |
| `locked` | 429 | limit dolub; `retryAfterSeconds` |
| `duplicateEmail` | 409 | bu e-poçtla hesab var |
| `invalid` | 400 | sahə boşdur və ya düzgün deyil |

`message` göstəriləcək mətndir, `errors` isə sahələr üzrə mətnlərdir. Adi səhifədə nəticə formanın
`data-auth-outcome` atributundadır.
