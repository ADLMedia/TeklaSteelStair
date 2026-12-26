🌐 [English](../README.md) | **Türkçe**

# TeklaSteelStair (`SteelStair` & `SteelStairPro`)

[![Release](https://img.shields.io/github/v/release/ADLMedia/TeklaSteelStair?style=flat-square)](https://github.com/ADLMedia/TeklaSteelStair/releases/latest)
[![CI](https://img.shields.io/github/actions/workflow/status/ADLMedia/TeklaSteelStair/ci.yml?label=CI&style=flat-square)](https://github.com/ADLMedia/TeklaSteelStair/actions/workflows/ci.yml)
[![Tekla Structures](https://img.shields.io/badge/Tekla%20Structures-19.0%20--%202026%2B-005A9C?style=flat-square)](https://www.tekla.com/)
[![.NET / C#](https://img.shields.io/badge/.NET-4.0%20%7C%204.8%20%7C%208.0%20(C%23)-512BD4?style=flat-square)](https://dotnet.microsoft.com/)
[![Lisans: MIT](https://img.shields.io/badge/Lisans-MIT-green.svg?style=flat-square)](../LICENSE)

**TeklaSteelStair**, **Tekla Structures (19.0 – 2026+)** için geliştirilmiş açık kaynaklı, parametrik çelik merdiven ve korkuluk modelleme eklenti paketidir (Tekla Open API C#). Birbirinden tamamen bağımsız iki eklenti (**`SteelStair` V1** ve **`SteelStairPro` V2**), Tekla API'sinden bağımsız paylaşılan 3B geometri motoru (`StairCore`), canlı CAD şematikli Türkçe/İngilizce WinForms arayüzleri ve tek dosya Windows kurulum sihirbazları içerir.

---

## Sürüm Karşılaştırması: `SteelStair` (V1) vs `SteelStairPro` (V2)

| Özellik | `SteelStair` (V1) | `SteelStairPro` (V2) |
| --- | --- | --- |
| **Tekla Eklenti Adı** | `SteelStair` (`Steel Stair`) | `SteelStairPro` (`Steel Stair Pro (Railing)`) |
| **Arayüz Sekme Sayısı** | **7 sekme** | **10 sekme** |
| **10 Merdiven Yerleşimi ve Döner Basamaklar** | ✅ | ✅ |
| **Alt / Üst Nokta Referans Modu** | ✅ | ✅ |
| **4 Limon Tipi** (Monocoque, Dualcoque, Düz / Testere Dişli Sac) | ✅ | ✅ |
| **Çerçeveli & U-Büküm Basamak + Ayrı Basamak İmalatı** | ✅ | ✅ |
| **Ara/Üst Sahanlık, Destek Kolonu, Taban Plakası & Bulonlar** | ✅ | ✅ |
| **Entegre Parametrik Korkuluk Sistemi** (Küpeşte, Dikme, Bağlantı, Dolgu) | ❌ | ✅ (3 özel sekme) |
| **Türkçe/İngilizce Arayüz + Dinamik CAD Şematikleri** | ✅ | ✅ |
| **Kurulum Sihirbazı** | `StairInstaller.exe` | `SteelStairProInstaller.exe` |

---

## Desteklenen Yerleşimler ve Mühendislik Özellikleri

- **10 Parametrik Merdiven Yerleşimi:**
  - Düz merdiven ve düz + ara sahanlıklı merdiven
  - 90° sahanlıklı dönüş (Sağ / Sol)
  - 90° 3 veya 4 döner basamaklı (*winder*) dönüş (Sağ / Sol)
  - 180° sahanlıklı dönüş (Sağ / Sol)
- **Referans Noktası ve Rıht Hesabı:** Alt noktadan yukarı veya üst kat kotuna göre (`AnchorMode.BottomPoint` / `TopPoint`) seçim ve otomatik rıht/basış hesabı (`RiserCalculator`).
- **Limon Kiriş Sistemleri:** Monocoque (tek orta omurga), Dualcoque (çift yan profil), düz sac ve testere dişli sac limon; gönyeli (*cranked miter*) veya alın (*butt*) birleşim seçenekleri.
- **Basamak ve Atölye Kontrolü:** Takviye lamalı (dikey, yatay, radyal) çerçeveli basamak veya U-büküm sac basamak, Z yönünde tolerans ve her basamağın ayrı imalat/montaj (*assembly*) olarak oluşturulması.
- **Uç Detayları, Kolonlar, Plakalar ve Bulonlar:** Alt/üst uç bağlantıları, ara sahanlık/üst uç/her ikisi için destek kolonları, `BoltXYList` bulon grupları (seçili delik iptali dahil) ve atölye/şantiye kaynakları.
- **Canlı Önizleme:** Değerler girilirken pencerede 3B, yan ve plan görünüşü ile uyarılar.
- **İlk Rıht (Şap Payı):** Şap dökülmeden kurulan merdivenlerde ilk rıht şap kalınlığı kadar yüksek olur, diğer rıhtlar eşit kalır.
- **Parametrik Korkuluk (`SteelStairPro` V2):** Küpeşte, dikme yerleşimi, bağlantı stilleri (üstten kaynak, taban plakalı, yan plakalı, köşebentli, standoff, basamak yanından) ve dolgu tipleri (ara kayıt, dikey çubuk, panel).

- **Merdivensiz korkuluk (`SteelRailing`, V2 ile kurulur):** Aynı korkuluk; platform, balkon, döşeme boşluğu veya rampa kenarında seçilen noktalara kurulur. Açık veya kapalı hat, 40°'den büyük her köşe açısı, istenirse yalnız duvar küpeştesi.

---

## Teknik Şematikler

| Düz Merdiven | 90° Sahanlıklı | 180° Sahanlıklı |
| :---: | :---: | :---: |
| ![Düz Merdiven Şematiği](images/schematic_geo_straight_en.png) | ![90 Derece Sahanlık Şematiği](images/schematic_geo_90_landing_en.png) | ![180 Derece Sahanlık Şematiği](images/schematic_geo_180_landing_en.png) |

| Sac Limon | Uç Detayları & Kolonlar | Korkuluk Sistemi (V2 Pro) |
| :---: | :---: | :---: |
| ![Sac Limon Şematiği](images/schematic_stringer_plate_en.png) | ![Uç ve Kolon Şematiği](images/schematic_ends_columns_en.png) | ![Korkuluk V2 Şematiği](images/schematic_railing_v2_en.png) |

---

## Kurulum (Son Kullanıcı)

1. [GitHub Releases](https://github.com/ADLMedia/TeklaSteelStair/releases/latest) sayfasından **`StairInstaller.exe`** (V1) ve/veya **`SteelStairProInstaller.exe`** (V2) dosyasını indirin.
2. Tekla Structures'ı kapatıp kurulum dosyasını çalıştırın.
3. Kurulum sihirbazı bilgisayarınızdaki Tekla Structures sürümlerini (`19.0` – `2026+`) otomatik tarar:
   - **Hazır derlemeli sürümler (`19.0`, `2023.0`, `2025.0`, `2026.0`):** Eklenti DLL'lerini, `.ail` dil dosyasını ve `.bmp` katalog ikonunu doğrudan kurar.
   - **Ara sürümler (ör. `2017i`, `2020.0`, `2022.0`, `2024.0`, `2027+`):** `DynamicPluginBuilder` ile makinenizdeki yerel Tekla API DLL'lerine karşı otomatik derleme yaparak kurar.
4. Tekla Structures'ı açıp **Applications & components** kataloğunda **`Steel Stair`** veya **`Steel Stair Pro`** olarak aratın.

---

## Kaynaktan Derleme ve Test

- **Birim testleri çalıştırma (Tekla kurulumu gerektirmez):**
  ```powershell
  dotnet test tests/StairCore.Tests/StairCore.Tests.csproj -c Release --nologo
  ```
- **Çoklu sürüm kurulum paketlerini derleme** (yerelde Tekla `19.0`, `2023.0`, `2025.0`, `2026.0` ve Python + `Pillow` gerekir):
  ```powershell
  .\build-all.ps1   # V1 -> dist/StairInstaller.exe
  .\build-pro.ps1   # V2 -> dist/SteelStairProInstaller.exe
  ```

Mimari detaylar için [ARCHITECTURE.md](ARCHITECTURE.md), sürüm notları için [CHANGELOG.md](CHANGELOG.md) ve üçüncü parti lisanslar için [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md) dosyalarına bakabilirsiniz.

---

## ADLMedia Tekla Araçları

ADLMedia ekosistemindeki diğer açık kaynaklı Tekla Structures araçları:

- [**TeklaDowngrader**](https://github.com/ADLMedia/TeklaDowngrader) — Tekla Structures sürüm düşürme / sürümler arası uyumluluk araçları.
- [**Lyta**](https://github.com/ADLMedia/Lyta) — Tekla Structures iş akışı ve üretkenlik araçları.
- [**FerroCore**](https://github.com/ADLMedia/FerroCore) — Çelik detaylandırma ve mühendislik çekirdek araçları.

---

## Lisans

[MIT Lisansı](../LICENSE) ile lisanslanmıştır — Copyright (c) 2026 Adil Şerif ÖZDEN (ADLMedia).
