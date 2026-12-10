<!-- ═══════════════════════════════════════════════════════════════
     File        : GITHUB-UPLOAD-GUIDE.md (.md)
     Description : Zero-to-live Persian walkthrough for publishing this project on GitHub.
     Author      : DeZ4p
     Telegram    : https://t.me/DeZ4p
     GitHub      : https://github.com/DeZ4p
     Email       : babak.inj3ct0r@gmail.com
     ═══════════════════════════════════════════════════════════════ -->

# 🚀 بردن GTA V Play App روی گیت‌هاب — راهنمای کامل صفر تا صد

> این راهنما فرض می‌کند هیچ چیزی روی گیت‌هاب ندارید. تا آخر برو، انتهایش یک ریپوی عمومی + یک ریلیز `v1.0.0` با سه فایل + یک ایشوی پین‌شده دارید.

---

## ۰) قبل از هر چیز: چه چیزی کجا می‌رود؟

قانون طلایی گیت‌هاب:

| چه چیزی | کجا می‌رود | چرا |
|---|---|---|
| **کد** (`.xaml`, `.cs`, `README`, `docs`) | داخل ریپو (`main`) | گیت برای متن ساخته شده |
| **`GtaVPlayApp-Setup-1.0.0.exe` (۶۴MB)** | **Releases → Assets** | فایل باینری داخل تاریخچهٔ گیت، ریپو را برای همیشه سنگین می‌کند |
| **`GtaVPlayApp-v1.0.0-portable.zip`** | Releases → Assets | همان دلیل |
| **`GtaVPlayApp-v1.0.0-source.zip`** | Releases → Assets | فایل آمادهٔ دانلود برای کسی که نمی‌خواهد `git clone` کند |

✅ در پروژهٔ ما این از قبل رعایت شده: `.gitignore` خط `installer/*.exe` را دارد و حجم ریپو فقط **۱٫۹MB** است.

---

## ۱) پیش‌نیازها (۱۰ دقیقه)

### الف) حساب گیت‌هاب
اگر ندارید: [github.com/signup](https://github.com/signup) — با همان ایمیل `babak.inj3ct0r@gmail.com` ثبت‌نام کنید تا با پروفایل DeZ4p هم‌خوان باشد.

### ب) نصب Git روی ویندوز
1. دانلود: [git-scm.com/download/win](https://git-scm.com/download/win)
2. نصب با تنظیمات پیش‌فرض (Next → Next → Install).
3. بررسی در PowerShell:
   ```powershell
   git --version
   ```
   باید چیزی مثل `git version 2.4x` بدهد.

### ج) احراز هویت — یکی از دو راه

**راه ۱ (توصیه‌شده، بدون ترمینال): GitHub Desktop**
[desktop.github.com](https://desktop.github.com) را نصب کنید؛ ورود با نام کاربری/رمز گیت‌هاب، و کار تمام است — نه توکن لازم است نه تنظیم SSH.

**راه ۲: Personal Access Token (برای کار با ترمینال)**
1. گیت‌هاب → راست‌بالا آواتار → **Settings**
2. پایین منوی چپ → **Developer settings**
3. **Personal access tokens → Tokens (classic) → Generate new token (classic)**
4. Note: `gtavplayapp-push` · Expiration: `90 days` · Scope: فقط ✅ **`repo`**
5. **Generate token** → رشتهٔ `ghp_...` را **همین یک بار** کپی کنید (دیگر نمایش داده نمی‌شود) و در جای امن نگه دارید.

> 🔐 این توکن مثل رمز عبور است: هرگز در کد، README یا چت نگذارید. اگر لو رفت، همان‌جا Revoke کنید.

---

## ۲) ساخت ریپوی خالی روی گیت‌هاب (۲ دقیقه)

1. برو به [github.com/new](https://github.com/new)
2. **Repository name:** `GtaVPlayApp`
3. **Description:** از فایل `docs/SEO-KEYWORDS.md` بخش ۱ کپی کنید:
   > `Fix GTA V "Error Code 0" on Windows (offline): one-click date launcher that pins the clock while you play and restores it when the game exits.`
4. **Public** ✅
5. ⚠️ **هیچ‌کدام** از تیک‌های «Add a README / .gitignore / license» را نزنید — ما همه را داریم و اگر بزنید، اولین push خطا می‌دهد.
6. **Create repository** → صفحه‌ای با دستورهای `git remote add origin ...` باز می‌شود. همان‌جا بمانید.

---

## ۳) آپلود کد — روش A: GitHub Desktop (ساده‌ترین)

1. GitHub Desktop → **File → Add local repository**
2. مسیر پوشهٔ پروژه را بدهید (جایی که `GtaVPlayApp.csproj` هست).
3. اگر گفت «not a git repository» یعنی گیت را ندیده؛ ولی پروژهٔ ما از قبل `git init` شده و کامیت دارد، پس مستقیم بازش می‌کند.
4. بالای پنجره → **Publish repository**
   - Name: `GtaVPlayApp` ✅
   - Description: همان متن بالا
   - **Keep this code private** را ❌ بردارید (یعنی عمومی)
5. **Publish repository** → تمام. کد روی `main` است.

---

> ⚠️ **مهم:** زیپ سورس (`GtaVPlayApp-v1.0.0-source.zip`) فقط فایل‌های پروژه را دارد و پوشهٔ `.git` **داخلش نیست** (هیچ آرشیو سورسی تاریخچه ندارد). پس اگر همان زیپ را باز کرده‌اید، قبل از `push` یک‌بار `git init` لازم است — که در دستورهای پایین و در اسکریپت آماده انجام شده است.

### سریع‌ترین راه: دوبار کلیک روی `FIRST-PUSH.bat`
داخل پوشهٔ سورس، فایل `FIRST-PUSH.bat` را اجرا کنید. خودش `git init` می‌زند، کامیت می‌کند، remote را روی `github.com/DeZ4p/GtaVPlayApp` می‌گذارد، `main` را push و تگ `v1.0.0` را می‌زند.

## ۴) آپلود کد — روش B: ترمینال (دقیق و قابل تکرار)

پوشهٔ پروژه را در PowerShell یا Git Bash باز کنید:

```bash
cd "مسیر\GtaVPlayApp"

# اگر مخزن تازه است (فقط بار اول):
git init -b main
git add -A
git commit -m "feat: v1.0.0 — GTA V Error Code 0 launcher"

# وصل کردن به گیت‌هاب  ← DeZ4p را عوض کنید
git remote add origin https://github.com/DeZ4p/GtaVPlayApp.git

# فرستادن کد
git push -u origin main
```

**در اولین push** یک پنجره باز می‌شود: `Sign in with your browser` (راحت‌ترین) یا `Token` → همان `ghp_...` را paste کنید.

> در پروژهٔ فعلی همهٔ کامیت‌ها از قبل ساخته شده‌اند؛ فقط دو دستور `remote add` و `push` لازم است.

### اگر خطا گرفتید (پرتکرارترین‌ها)

| خطا | معنی | راه‌حل |
|---|---|---|
| `remote origin already exists` | قبلاً وصل شده | `git remote set-url origin https://github.com/DeZ4p/GtaVPlayApp.git` |
| `Authentication failed` | توکن/ورود غلط | GitHub Desktop استفاده کنید یا توکن تازه با scope `repo` بگیرید |
| `rejected ... fetch first` | ریپو روی سایت کامیت دارد | `git pull --rebase origin main` بعد `git push` |
| `Permission denied (publickey)` | SSH تنظیم نشده | از آدرس `https://...` استفاده کنید، نه `git@...` |
| `src refspec main does not match any` | روی شاخهٔ دیگری هستید | `git branch -M main` بعد دوباره push |
| `file is 100.00 MB` | فایل بزرگ داخل گیت | نباید اتفاق بیفتد؛ `installer/*.exe` در `.gitignore` است — با `git status` چک کنید |

---

## ۵) توضیح و Topics — همان جایی که «پیدا شدن» اتفاق می‌افتد

در صفحهٔ ریپو → سمت راست، کنار About → **⚙ (شهباز)**:

- **Description:** همان یک خط انگلیسی (مهم‌ترین فیلد برای جست‌وجوی داخل گیت‌هاب و گوگل)
- **Website:** خالی بگذارید یا لینک ریلیز
- **Topics:** این ۱۸ تگ را خط‌به‌خط اضافه کنید:
  ```
  gta-v  gta5  offline  single-player  error-code-0  gta-v-fix  date-fix
  system-date  launcher  wpf  dotnet  windows  csharp  persian  rtl  gaming  troubleshooting
  ```
- ✅ **Issues** روشن باشد (پیش‌فرض روشن است)

---

## ۶) ساخت ریلیز `v1.0.0` و آپلود سه فایل

1. صفحهٔ ریپو → **Releases** (ستون راست) → **Create a new release**
2. **Choose a tag** → تایپ کنید `v1.0.0` → **Create new tag on publish**
3. **Target:** `main`
4. **Release title:** `v1.0.0 — GTA V Error Code 0 fix for Windows`
5. **Describe this release:** متن آمادهٔ `docs/SEO-KEYWORDS.md` بخش ۴ را کپی/پیست کنید
6. **Attach binaries** — این سه فایل را بکشید و رها کنید:
   - `installer/GtaVPlayApp-Setup-1.0.0.exe` — نصب‌کننده
   - `GtaVPlayApp-v1.0.0-portable.zip` — پرتابل
   - `GtaVPlayApp-v1.0.0-source.zip` — سورس
7. ✅ **Set as the latest release**
8. **Publish release**

از این لحظه لینک `https://github.com/DeZ4p/GtaVPlayApp/releases/latest` کار می‌کند — همان لینکی که در README گذاشته شده و همه‌جا می‌دهید.

> ⏳ آپلود ۶۴MB روی اینترنت معمولی چند دقیقه طول می‌کشد؛ صفحه را نبندید تا نوار پیشرفت تمام شود.

---

## ۷) ایشوی پین‌شده — ترفند اصلی «سریع پیدا شدن»

این کار بیشتر از هر چیز دیگری باعث می‌شود کسی که «GTA V error code 0» را در گیت‌هاب جست‌وجو می‌کند به شما برسد، چون عنوان ایشو در نتایج گیت‌هاب و گوگل ایندکس می‌شود.

1. **Issues → New issue → Blank issue**
2. **Title:** `GTA V Error Code 0 — fix (Windows 10/11, offline)`
3. **Body:**
   ```markdown
   If GTA V closes instantly or shows **Error Code 0**, the cause is the Windows system date,
   not the game files.

   **Fix in 3 steps**
   1. Download the launcher → https://github.com/DeZ4p/GtaVPlayApp/releases/latest
   2. Point it at `...\Grand Theft Auto V\PlayGTAV.exe`
   3. Press **Launch game** and accept the UAC prompt once.

   The app sets the date the game expects, keeps it pinned while you play, and restores your
   real clock within ~2 seconds of the game closing — safely, even after a crash.

   ---
   ❓ Still failing? Reply here with the exact error text and your Windows version.
   🧰 Full symptom list: docs/TROUBLESHOOTING.md
   ```
4. **Submit new issue** → بعد از ثبت، سمت راست ایشو → **Pin issue**

---

## ۸) چند بهبود که ارزشش را دارد (۵ دقیقه)

- **سکرین‌شات در README:** یک عکس از داشبورد بگیرید، در ریپو آپلود کنید (Issues → در ادیتور README فایل را drag کنید، لینک ساخته می‌شود) و زیر تیتر بگذارید. نرخ ستاره‌گرفتن چند برابر می‌شود.
- **توضیح فارسی هم زیر انگلیسی اضافه کنید** (در About → Description فقط انگلیسی جا دارد، فارسی را در اولین خط README بگذارید).
- **Discussions را روشن کنید** تا سؤال‌ها به‌جای ایشو، آنجا جمع شوند.
- **Releases → Edit** اگر بعداً متنی را اصلاح کردید؛ تگ را دست نزنید.

---

## ۹) دفعهٔ بعد: نسخهٔ جدید (مثلاً ۱٫۰٫۱)

```bash
# ۱) نسخه را در ۹ جا بالا ببرید (csproj ×3، ViewModel، setup.nsi، README ×3، CHANGELOG)
# ۲) بیلد و بسته‌بندی
dotnet publish -c Release -r win-x64 --self-contained ^
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o publish-sc
makensis -DAPP_ICON="%CD%\app.ico" -DPUBLISH_DIR="%CD%\publish-sc" ^
         -DOUTFILE="%CD%\installer\GtaVPlayApp-Setup-1.0.1.exe" installer\setup.nsi

# ۳) کامیت و پوش
git add -A
git commit -m "fix: v1.0.1 — ..."
git push origin main

# ۴) تگ و ریلیز (یا از سایت)
git tag v1.0.1
git push origin v1.0.1
```

بعد از push تگ، گیت‌هاب خودش صفحهٔ Draft release را نشان می‌دهد → فایل‌ها را attach کنید.

---

## ۱۰) چک‌لیست نهایی (تیک بزن)

- [ ] حساب گیت‌هاب ساخته شد / وارد شدم
- [ ] Git نصب است (`git --version` جواب می‌دهد)
- [ ] ریپوی `GtaVPlayApp` عمومی ساخته شد **بدون** README/`.gitignore` از سایت
- [ ] کد روی `main` آپلود شد (GitHub Desktop یا ترمینال)
- [ ] Description + ۱۸ Topic اضافه شد
- [ ] ریلیز `v1.0.0` ساخته شد و **۳ فایل** ضمیمه شد
- [ ] ایشوی `GTA V Error Code 0 — fix` ثبت و **Pin** شد
- [ ] لینک `releases/latest` باز می‌شود و فایل نصب‌کننده دانلود می‌شود
- [ ] در حالت ناشناس (Incognito) ریپو را دیدم: صفحه درست بالا می‌آید
- [ ] توکن گیت‌هاب در هیچ فایلی نیست (`git log -p | findstr ghp_` باید خالی باشد)

---

## ۱۱) امنیت (مهم)

- توکن را هیچ‌وقت داخل README، کد یا اسکرین‌شات نگذارید.
- اگر اشتباهی کامیت شد: توکن را **Revoke** کنید، سپس فایل را پاک و کامیت کنید (تاریخچه پاک نمی‌شود، ولی توکن باطل شده بی‌ارزش است).
- فایل `settings.json` کاربران هرگز داخل ریپو نمی‌رود (در `%LOCALAPPDATA%` است) — چیزی برای نگرانی نیست.
- اگر بعداً خواستید باینری‌ها را با امضای دیجیتال منتشر کنید، به گواهی Code Signing نیاز دارید (هزینهٔ جدا).

---

**DeZ4p** · [t.me/DeZ4p](https://t.me/DeZ4p) · [github.com/DeZ4p](https://github.com/DeZ4p) · babak.inj3ct0r@gmail.com
