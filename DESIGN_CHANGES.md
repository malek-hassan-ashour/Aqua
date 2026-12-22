# Aqua Browser — تطبيق التصميم الجديد

تم نسخ تصميم الصورة المرفقة (Aqua Browser) إلى كود التطبيق بالكامل.

## الملفات المعدّلة

| الملف | التغيير |
| --- | --- |
| `src/Aqua.Browser.Desktop/NewTab/newtab.html` | الصفحة الرئيسية الجديدة بالكامل: خلفية الأمواج الفيروزية متعددة الطبقات، شعار الكرة الزرقاء اللامعة، الساعة الحية + "Discover the flow"، صندوق البحث الزجاجي، 8 اختصارات (GitHub, YouTube, Figma, Dribbble, Wikipedia, Notion, Unsplash, Weather)، وبطاقتا "Today's Flow" و"Weather" أسفل الصفحة — مع دعم الوضع الداكن والحفاظ على بروتوكول WebView2 (`navigate|`, `search|`) |
| `src/Aqua.Browser.Desktop/MainWindow.xaml` | إعادة هيكلة الواجهة: شريط تبويبات علوي أفقي (زر النافذة يساراً ثم تبويب "Aqua Browser" وزر +)، شريط أدوات فيه أزرار التنقل يميناً ويساراً وشريط عنوان مركزي بيضاوي يعرض `aqua://home` مع قفل وأيقونات الصفحة، وشريط جانبي من 6 عناصر: Home (نشط بإطار فيروزي متوهج)، Dashboard، Research - Sea Conservation، Design Inspo، Tech News، Workspace |
| `src/Aqua.Browser.Desktop/MainWindow.xaml.cs` | معالجات التنقل الجديدة للشريط الجانبي، منطق طي الشريط الجانبي (وضع الأيقونات فقط)، وعرض `aqua://home` في شريط العنوان |
| `src/Aqua.Browser.Desktop/Themes/Light.xaml` | لوحة ألوان فاتحة جديدة: رمادي فاتح للكروم + أبيض لشريط الأدوات + لمسات فيروزية |
| `src/Aqua.Browser.Desktop/Themes/Dark.xaml` | لوحة داكنة متناسقة بنفس الأزرار والموارد |
| `src/Aqua.Browser.Desktop/Themes/Tokens.xaml` | عرض الشريط الجانبي 220 ولون التمييز الفيروزي `#3BA7A5` |
| `src/Aqua.Browser.Desktop/Themes/Icons.xaml` | أيقونات جديدة: شبكة، سمكة، مصباح، جريدة، حقيبة، أعمدة |
| `Resources/Localization/Strings.en.xaml` + `Strings.ar.xaml` | نصوص تلميحات جديدة للشريط الجانبي (إنجليزي + عربي) |
| `Resources/favicon.png` + `NewTab/favicon.png` + `Resources/app-icon.ico` | أيقونة الكرة الزرقاء اللامعة ذات الأمواج البيضاء |

## الربط الوظيفي للشريط الجانبي

- **Home** → الصفحة الرئيسية (`aqua://home`)
- **Dashboard** → لوحة إحصائيات Aqua Shield
- **Research - Sea Conservation** → صفحة الحفاظ على البحار في ويكيبيديا
- **Design Inspo** → Dribbble
- **Tech News** → Hacker News
- **Workspace** → Notion

## ملاحظات

- عنصرا الطقس و"Today's Flow" نصوص ثابتة كما في التصميم؛ الساعة حية.
- للتشغيل على ويندوز: `dotnet build` ثم `dotnet run --project src/Aqua.Browser.Desktop` (راجع BUILDING.md).
- `Aqua-Design-Preview.html` معاينة تعمل في أي متصفح مباشرة دون بناء.

---

# What changed (English summary)

The attached design image was copied into the app: full new-tab hero page (layered teal waves, glossy orb logo, live clock + "Discover the flow", frosted search box, 8 quick links, bottom widgets, dark mode), a restructured window (top tab strip, toolbar with centered pill omnibox showing `aqua://home`, 6-item sidebar with the active Home pill), new light/dark themes, new icons, localized tooltips (EN/AR), and a generated glossy orb favicon/app icon. All XAML names, handlers and resource keys were cross-checked to keep the project compiling.
