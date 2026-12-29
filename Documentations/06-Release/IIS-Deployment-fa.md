# راهنمای استقرار روی IIS و SQL Server

## ۱. پیش‌نیازهای سرور (یک بار)
1. نصب **ASP.NET Core Hosting Bundle برای .NET 8** (از سایت دات‌نت، بخش Download .NET 8 → Hosting Bundle) و بعد `iisreset`.
2. فعال بودن قابلیت IIS روی ویندوز سرور.
3. یک گواهی HTTPS معتبر برای دامنه API (در IIS: Bindings → https).

## ۲. گرفتن بسته انتشار
در GitHub: تب Actions → `publish-package` → Run workflow. بعد از پایان، فایل zip از بخش Artifacts دانلود می‌شود (به NuGet روی سرور یا سیستم خودتان نیازی نیست).
zip را در مثلاً `C:\inetpub\mahyar-api` باز کنید.

## ۳. ساخت سایت
- Application Pool جدید: **.NET CLR version = No Managed Code**، Identity = `ApplicationPoolIdentity`.
- Site جدید با مسیر فیزیکی بالا و همان Pool.
- روی پوشه برنامه به کاربر `IIS AppPool\<نام pool>` دسترسی **Read** بدهید.

## ۴. دیتابیس
- فایل‌های `1-main.sql` و `2-identity.sql` که از CI گرفته‌اید را در SSMS روی دیتابیس اجرا کنید (idempotent هستند، تکرار ضرری ندارد).
- برای production به‌جای `sa` یک login محدود بسازید:
  ```sql
  CREATE LOGIN mahyar_app WITH PASSWORD = '<رمز قوی>';
  USE Mahyar; CREATE USER mahyar_app FOR LOGIN mahyar_app;
  ALTER ROLE db_datareader ADD MEMBER mahyar_app;
  ALTER ROLE db_datawriter ADD MEMBER mahyar_app;
  ```
  (اسکریپت‌های migration را با کاربر مدیر اجرا کنید، نه با این login.)
- مهم: رمز `Dpk@12345` داخل ریپو فقط برای توسعه است. روی سرور واقعی حتماً با متغیر محیطی جایگزینش کنید (بند ۵).

## ۵. تنظیمات سرّی (خارج از ریپو)
در IIS Manager → سایت → Configuration Editor → `system.webServer/aspNetCore` → `environmentVariables` این‌ها را اضافه کنید:

| نام | مقدار |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__Mahyar` | connection string دیتابیس با login محدود |
| `Jwt__SigningKey` | کلید تصادفی بلند (حداقل ۶۴ بایت، base64) |
| `Logging__Json` | `true` (اختیاری، لاگ JSON) |
| `Cors__AllowedOrigins__0` | آدرس برنامه وب شما، مثلاً `https://app.example.com` (فقط اگر کلاینت مرورگری دارید) |
| `ForwardedHeaders__KnownProxies__0` | IP پروکسی جلوی برنامه (فقط اگر پشت reverse proxy/load balancer هستید) |

کلید JWT را با این دستور PowerShell روی سیستم دیگری می‌توانید بسازید، یا هر مولد تصادفی ۶۴ بایتی base64:
`[Convert]::ToBase64String((1..64 | % { Get-Random -Max 256 }))`

## ۶. بررسی سلامت
- `https://<دامنه>/health/live` باید `Healthy` بدهد (برنامه بالاست).
- `https://<دامنه>/health/ready` باید `Healthy` بدهد (هر دو دیتابیس در دسترس‌اند). اگر `Unhealthy` بود، connection string و دسترسی login را ببینید.
- مانیتورینگ را روی `/health/ready` بگذارید (مثلاً هر دقیقه).

## ۷. بکاپ
فایل `tools/ops/backup-mahyar.sql` را در SQL Server Agent به‌صورت دو Job بگذارید: FULL روزانه، LOG هر ۱۵ دقیقه (`@Mode`). پوشه بکاپ روی دیسک جدا و یک کپی بیرون از سرور. ماهی یک بار restore آزمایشی انجام دهید.

## ۸. بعد از اولین استقرار
1. ساخت ادمین: طبق تنظیمات bootstrap ادمین (راهنمای sprint 9).
2. ایمپورت قرآن و ترجمه، سپس `POST /api/v1/content/search/rebuild`.
3. (اختیاری) تست بار با `tools/loadtest/quran-read.js` روی کپی staging.

## ۹. به‌روزرسانی
zip جدید → `app_offline.htm` را در پوشه بگذارید → فایل‌ها را جایگزین کنید (appsettings را نه) → اسکریپت SQL جدید → `app_offline.htm` را حذف کنید.
