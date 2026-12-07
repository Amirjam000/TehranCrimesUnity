# Tehran Crimes Unity 3D URP (LAC Open-World • Android `arm64-v8a`)

پروژه کامل بازی جهان‌باز سه‌بعدی **تهران کرایمز آنلاین** ساخته‌شده با موتور **Unity 2022.3 LTS + Universal Render Pipeline (URP)**، گرافیک بسیار بالا (ACES Filmic، HDR Bloom، Real-Time Reflection Probe، سایه‌های نرم ۴-کاسکیدی، تکسچرهای PBR 512px با Normal Map و Emission شب، مدل‌های سه‌بعدی Smooth-Shaded `.obj`)، فیزیک واقعی **`WheelCollider`** و شبکه محلی **Port 7000 Wi-Fi Subnet Scanner**.

## نحوه ساخت خودکار فایل APK (IL2CPP `arm64-v8a`) از طریق GitHub Actions
موتور Unity برای کامپایل روی سرورهای GitHub Actions نیاز به لایسنس رایگان **Unity Personal** دارد (بدون نیاز به نصب Unity روی کامپیوتر):

1. وارد تب **Actions** همین مخزن شوید، ورک‌فلو **`Request Unity Personal License (.alf)`** را اجرا کنید و فایل `.alf` خروجی را دانلود کنید.
2. فایل `.alf` را در سایت رسمی [license.unity3d.com/manual](https://license.unity3d.com/manual) آپلود کنید (اکانت رایگان Unity Personal) تا فایل `.ulf` دریافت شود.
3. در تنظیمات مخزن (**Settings → Secrets and variables → Actions**) این ۳ مقدار را ذخیره کنید:
   - `UNITY_LICENSE` ← متن داخل فایل `.ulf`
   - `UNITY_EMAIL` ← ایمیل اکانت Unity
   - `UNITY_PASSWORD` ← رمز اکانت Unity
4. ورک‌فلو **`Build Unity 3D URP Android APK (arm64-v8a)`** را اجرا کنید تا فایل **`TehranCrimesUnity-v1.0.0-arm64-v8a.apk`** به‌صورت خودکار ساخته و در بخش **Releases** منتشر شود!
