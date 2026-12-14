<p align="right"><a href="README.en.md"><strong>अ</strong> ↔ A</a></p>

# अद्वैतग्रन्थाः

**अद्वैतवेदान्तस्य** (`प्रस्थानत्रयी`, `प्रकरणग्रन्थाः`, `स्तोत्राणि`, `शिष्यग्रन्थाः` च) **४० संस्कृतग्रन्थानां** प्रामाणिकटीकानां च कृते १००% अन्तर्जालरहितः स्वाध्याय-पठन-अनुप्रयोगः — **macOS** (`SwiftUI + CoreText`), **Windows** (`WPF + .NET 8`), तथा **Android** (`Kotlin + Jetpack Compose`) यन्त्रेभ्यः यन्त्रानुगुणं निर्मितः।

**जालस्थानम् अवतरणं च:** https://advaita-granthaah.github.io/

---

## नूतनम् — v1.0.38

- **Eczar-अक्षरविन्यासः** — macOS, Windows, Android च; विसर्गे शिरोरेखा-दोषो नास्ति, `द्भ` संयुक्ताक्षरं च स्पष्टम्।
- **टीका स्वपाठमेव दर्शयति** — या टीका यस्य मन्त्रस्य नास्ति तत्र टीका-खण्डं न दृश्यते।
- **Android पटलानि** — ⋮ पटले अक्षरम्/वर्णः फलके; ग्रन्थालये भाषा, अक्षर-विन्यासः, वर्णश्च; दृश्यं केवलं पट्टिकायाः अधस्तात्।
- **पुनःस्थापना-चिह्नानि** — अक्षर-प्रमाणे, पङ्क्त्यन्तराले, पत्रोष्णतायां च सर्वेषु यन्त्रेषु।
- **यत्र स्थगितम्** — ग्रन्थसूचौ प्रगतिः स्वभागस्य शब्देषु; अन्वेषणं शब्दे एव नयति।
- **Windows** — अन्तः-अद्यतनम्, अन्वेषण-प्रकाशनम्, अन्तरफलक-प्रमाणं च।

---

## चलच्चित्र-दर्शनम् (UI Demo)

https://github.com/user-attachments/assets/f23a0cd2-3745-4d30-9113-bb0a47c70e52

---

## चित्रदर्पणम्

| macOS — पार्श्वे पठनपटलम् (`पत्रम्`) | macOS — ग्रन्थसूची (`शुक्लम्`) |
| :---: | :---: |
| ![macOS पठनपटलम् पत्रम्](https://advaita-granthaah.github.io/screenshots/macos-reader-sepia.png) | ![macOS ग्रन्थसूची शुक्लम्](https://advaita-granthaah.github.io/screenshots/macos-library-light.png) |

| Windows — पठनपटलम् (`रात्रिः`) | Android — दूरवाणी फलकं च (`पार्श्वे`) |
| :---: | :---: |
| ![Windows पठनपटलम् रात्रिः](https://advaita-granthaah.github.io/screenshots/windows-reader-dark.png) | ![Android दूरवाणी फलकं च](https://advaita-granthaah.github.io/screenshots/android-phone-tablet.png) |

---

## यन्त्राणि संरचना च

### macOS (`macos-swift/`)
- **Apple यन्त्रानुगुणः एकप्रक्रिया-अनुप्रयोगः**: `Swift`, `SwiftUI`, `AppKit`, तथा `libsqlite3` द्वारा निर्मितः।
- **देवनागरी-अक्षरविन्यासः**: पारम्परिक-संस्कृत-संयुक्ताक्षर-शुद्ध्यर्थम् (`ब्रह्मसूत्राणि`, `द्वितीयोऽध्यायः`, `शङ्कर`, `त्त्व`, `ङ्ख`) Apple CoreText सहितं `Kohinoor Devanagari` प्रयुज्यते।
- **अल्प-स्मृति-भारः**: `LazyVStack` + `ScrollViewReader` तथा पादानुसारेण खण्डशः पठन-व्यवस्था।
- **लघूपायाः**: `⌘F` (अन्वेषणम्), `⌘N` (नूतन-गवाक्षः), `⌘1` / `⌘2` / `⌘3` (`पत्रम्` / `शुक्लम्` / `रात्रिः`), `⌘+` / `⌘-` (अक्षरप्रमाणम्)।
- **Homebrew द्वारा संस्थापनम्**:
  ```bash
  brew install --cask GranthaSangraha/tap/advaita-granthaah
  ```
  नूतनीकरणार्थम्: `brew update && brew upgrade --cask advaita-granthaah` *(प्रथमवारं Gatekeeper अवरोधे सति अधः दत्तम् `xattr` आदेशं चालयन्तु।)*
- **पूर्वनिर्मित-`.dmg` संस्थापनम् (Gatekeeper सूचना)**: macOS संस्करणम् Apple-द्वारा प्रमाणितं हस्ताक्षरितं वा नास्ति; अतः macOS Gatekeeper अवरोधं दर्शयितुम् अर्हति (`"Advaita GranthaaH.app" is damaged` अथवा `"cannot be verified"`)। `Advaita GranthaaH.app` इत्येतत् **Applications** मध्ये स्थापयित्वा Terminal मध्ये एकवारं चालयन्तु:
  ```bash
  xattr -cr "/Applications/Advaita GranthaaH.app"
  ```
  *(अथवा **System Settings → Privacy & Security** मध्ये **Open Anyway** नुदन्तु।)*

### Windows (`windows-native/`)
- **Windows यन्त्रानुगुणः WPF अनुप्रयोगः (.NET 8)**: `AdvaitaGranthaaH.Core`, `AdvaitaGranthaaH.Wpf`, तथा `AdvaitaGranthaaH.Tests` इत्येतेषु विभक्तः, `Microsoft.Data.Sqlite` सहितः।
- **संस्थापकः वहनीय-विधिः च (`installer.iss`)**: एकसञ्चिका-Inno Setup संस्थापकः (`Advaita.GranthaaH_<version>_win-x64-setup.exe`):
  - **मानक-स्थापनम् (Program Files)**: Start Menu तथा Desktop लघूपायान् निर्माति, उपयोक्तृ-दत्तांशं च `%LocalAppData%\AdvaitaGranthaaH\user_data.sqlite` मध्ये रक्षति।
  - **वहनीय-विधिः**: `portable.marker` सहितं स्वतन्त्रं पुटकं, यत्र `user_data.sqlite` सञ्चिका `AdvaitaGranthaaH.exe` पार्श्वे एव तिष्ठति।
- **लघूपायाः**: `Ctrl+F` (अन्वेषणम्), `Ctrl+N` (नूतन-गवाक्षः), `Ctrl+1` / `Ctrl+2` / `Ctrl+3` (`पत्रम्` / `शुक्लम्` / `रात्रिः`), `Ctrl+` / `Ctrl-` (अक्षरप्रमाणम्)।
- **पूर्वनिर्मित-`setup.exe` संस्थापनम् (SmartScreen सूचना)**: Windows संस्थापकः Authenticode-द्वारा हस्ताक्षरितः नास्ति; अतः **Windows Defender SmartScreen** *"Windows protected your PC"* (*Unknown publisher*) दर्शयितुम् अर्हति। अग्रे गन्तुं **More info → Run anyway** नुदन्तु (अथवा PowerShell मध्ये `Unblock-File .\Advaita.GranthaaH_*_win-x64-setup.exe` चालयन्तु)।

### Android (`android/`)
- **Kotlin + Jetpack Compose**: १००% अन्तर्जालरहितः, अनुज्ञा-शून्यः Android पठन-अनुप्रयोगः (`com.advaitagranthaah.reader`) — शुद्धसंस्कृत-पटलेन, अन्तर्निहित-JSON-ग्रन्थसङ्ग्रहेण, चिह्नितैः, स्वागत-परिचयेन च युक्तः।
- **पूर्वनिर्मित-`.apk` संस्थापनम् (Play Protect सूचना)**: APK सञ्चिका Google Play Store द्वारा न, अपितु GitHub Releases द्वारा दीयते; अतः Android **"Install unknown apps"** अनुज्ञां पृच्छति, **Google Play Protect** च अनप्रमाणित-निर्मातृ-सूचनां दर्शयितुम् अर्हति (**More details → Install anyway** नुदन्तु)। एषा APK सञ्चिका स्थायि-कुञ्ज्या हस्ताक्षरिता अस्ति, तथा **शून्य-Android-अनुज्ञाः** उद्घोषयति।

---

## अध्ययन-वैशिष्ट्यानि

- **१००% संस्कृत-पटलम्**: सर्वेषु ४० ग्रन्थेषु यथार्थ-विभागनामानि (`विभागः`, `खण्डः`, `प्रश्नः`, `मुण्डकम्`, `प्रकरणम्`, `वल्ली`, `अध्यायः`, `परिच्छेदः`, `सूत्रम्`, `स्तोत्रम्`)।
- **त्रि-पटलम् + `पार्श्वे` दृष्टिः**: मूलं, भाष्यम्, चयनयोग्याः टीकाश्च (`रत्नप्रभा`, `न्यायनिर्णयः`, `भामतीव्याख्या`, `पञ्चपादिका`, `आनन्दगिरिटीका`, `बृहदारण्यकवार्तिकम्`, `वनमालाव्याख्या`, `तैत्तिरीयवार्तिकम्` इत्याद्याः) युगपत् पठन्तु।
- **श्रेणीबद्ध-सञ्चरणम्**: अध्याय-चक्रिकाः, पाद-चक्रिकाः (`प्रथमः पादः` .. `चतुर्थः पादः`), अधिकरण-चिह्नानि, सर्वत्र च `↑` / `↓` द्रुत-बाणाः।
- **तत्क्षणम् अन्तर्जालरहित-अन्वेषणम्**: देवनागरी-मात्रा-सचेतनं पूर्णपाठावेषणम् (macOS/Windows मध्ये SQLite FTS5, Android मध्ये स्मृति-अन्वेषणम्) प्रकाशितांशैः सम्पूर्णग्रन्थ-वर्तमानग्रन्थ-शोधनेन च सह।
- **वर्णाः अक्षरविन्यासः च (`अआ`)**: यन्त्रानुगुणः `स्वतः`, उष्णता-नियन्त्रितं `पत्रम्`, `शुक्लम्`, `रात्रिः` च; अक्षरप्रमाण-पङ्क्त्यन्तर-नियन्त्रणं च।
- **चिह्नितानि, उद्धरण-प्रतिलिपिः, स्वागत-परिचयः च**: macOS/Windows मध्ये बहु-गवाक्षाः, Android मध्ये अनुज्ञा-शून्यं `.apk`, सप्रमाण-उद्धरण-प्रतिलिपिः, `चिह्नितानि`, तथा ६-सोपान-युक्तः संस्कृत-`स्वागत-परिचयः`।

---

## स्थानीय-निर्माणम्

### macOS
```bash
bash scripts/package_macos.sh --install
# अथवा सार्वत्रिक-.app + .dmg निर्माणार्थम्:
bash scripts/package_macos.sh --universal --dmg
```

### Windows
```powershell
dotnet test windows-native/AdvaitaGranthaaH.Tests/AdvaitaGranthaaH.Tests.csproj -c Release
dotnet publish windows-native/AdvaitaGranthaaH.Wpf/AdvaitaGranthaaH.Wpf.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist/win-x64
```

### Android
```bash
python3 scripts/export_corpus_json.py --db resources/corpus.sqlite --out-dir android/app/src/main/assets/advaita_granthaah
cd android && gradle assembleDebug
```

---

## ग्रन्थसङ्ग्रह-प्रणाली एकीकृत-संस्करणानि च

- `scripts/fetch_advaita_sharada.py` — ४० ग्रन्थान् सटीकान् `corpus_json/` मध्ये आनयति (`scripts/curated/` सहितम्; `corpus_json/` `.gitignore` मध्ये अस्ति)। नूतन-सङ्ग्रहाय एव हस्तेन चालनीया, ततः `scripts/build_corpus_db.py` द्वारा `resources/corpus.sqlite` निर्मातव्यम्।
- `scripts/export_corpus_json.py` — प्रतिबद्धं `resources/corpus.sqlite` Android-निर्माणाय (`release.yml`) JSON-रूपेण निर्याति, येन प्रतिसंस्करणं जालात् आनयनम् अनावश्यकं भवति।
- `scripts/build_corpus_db.py` — `resources/corpus.sqlite` मध्ये देवनागरी-`tokenchars` सहितं SQLite FTS5 कोषं निर्माति।
- `VERSION` — macOS, Windows, Android इत्येतेषां सर्वेषां कृते एकं संस्करण-सङ्ख्या-मूलम्।
- `.github/workflows/release.yml` — `v<VERSION>` इत्यस्य टङ्कने (अथवा `workflow_dispatch` द्वारा) macOS `.dmg`, Windows `setup.exe`, Android `.apk` च युगपत् निर्माय एकस्मिन् GitHub Release मध्ये प्रकाशयति।
- `scripts/release_macos.sh` / `scripts/release_windows.ps1` — ऐच्छिक-स्थानीय-निर्माण-प्रकाशन-लिपयः।

---

## आभारः अव्यावसायिक-सूचना च

- सर्वे संस्कृतग्रन्थाः प्रामाणिकटीकाश्च<br>
  **[अद्वैतशारदा (श्रीशृङ्गेरीशारदापीठम्)](https://advaitasharada.sringeri.net/)** तथा प्रामाणिक-सार्वजनिक-देवनागरी-संस्करणेभ्यः (श्रीविष्णुसहस्रनामस्तोत्रम् सशाङ्करभाष्यम् — श्रीवाणीविलासमुद्रणालयः / Ambuda तथा संस्कृत-विकिस्रोतसः) सङ्गृहीताः।
- **अद्वैतग्रन्थाः** एकं निःशुल्कं, मुक्तस्रोतम्, अव्यावसायिकं च स्वाध्याय-पठन-साधनम् अस्ति।

---

## अनुज्ञापत्रम्

[MIT अनुज्ञापत्रस्य](LICENSE) अन्तर्गतं प्रकाशितम्।
