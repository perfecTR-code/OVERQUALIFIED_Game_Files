# OVERQUALIFIED — Proje Anayasası ve Geliştirme Kuralları

Unity 6 (`6000.1.9f1`) URP birinci şahıs korku / hızlı nişancı projesi.
Repository: `perfecTR-code/OVERQUALIFIED_Game_Files` (`main` branch, 2 kişilik ortak ekip).
Ana sahne: `Assets/Scenes/SampleScene.unity`.

---

## 1. Dokunulmaz Kurallar (Invariants)

1. **`FPSWeaponSocket` Koruması:**
   - Kullanıcı açıkça istemedikçe `Pistol_L`, `ShotGun_C` veya `AK74` üzerindeki `FPSWeaponSocket` değerlerine (`positionOffset`, `rotationOffset`, `scaleOffset`, `targetBoneName`) asla dokunma veya script ile sıfırlama.
   - Kilitli AK-74 referansı: `targetBoneName: hand_L.R`, `positionOffset: (0.0026, 0.0066, 0.004)`, `rotationOffset: (462.5, 35.6, 25)`, `scaleOffset: (0.055, 0.055, 0.055)`.
2. **Açık Unity Editör Kuralı:**
   - Kullanıcıda Unity Editor canlı açıkken asla `Unity.exe -batchmode` başlatma (`Temp/` ve `Library/` kilitlenir).
   - Kod derleme ve proje sağlığı doğrulaması için daima Roslyn tabanlı [qa_check.ps1](file:///c:/Users/perfecTR/korku/.agents/skills/unity-qa-check/scripts/qa_check.ps1) script'ini çalıştır.
   - `[InitializeOnLoad]` içine açılışta otomatik `OpenScene`, `SaveScene` çağıran veya Inspector/socket değerlerini ezen kod koyma (`SessionState` her Unity yeniden başlatmada sıfırlanır!).
3. **Kayıtlı Kullanıcı Ayarları (`PlayerPrefs`) Koruması:**
   - `RifleAnimSpeeds_ConfigV1` (`F8`) ve `WeaponSwaySystem_ConfigV1` (`F9`) anahtarlarını topluca silme.
   - Save JSON sınıflarına yeni alan eklediğinde `ImportFromJson()` içinde `0f` varsayılanına karşı koruma (`> 0.01f ? ... : fallback`) uygula.
4. **Sınıf Adı ve Menü Koordinasyonu:**
   - `RifleAnimationTweakUI` sınıf adını koru (GUID değişirse `SampleScene.unity` bağlantısı kopar; menü şu an hem AK-74 hem Pompalı sekmelerini yönetir).
   - Canlı menüler açıkken kamera kilitlenmemeli ve ateş/sallanma tetiklenmemeli (`WeaponSwaySystem.IsMenuOpen`, `WeaponVFXManager.IsMenuOpen`, `RifleAnimationTweakUI.IsMenuOpen`).

---

## 2. Mimari Harita ve Kısayollar

### Canlı Oyun İçi Ayar Menüleri
- **`F8`** — [RifleAnimationTweakUI.cs](file:///c:/Users/perfecTR/korku/Assets/Game/Codes/Karakter/RifleAnimationTweakUI.cs): **AK-74** ve **Pompalı (Shotgun)** sekme geçişli animasyon hızı merkezi (Duruş, WASD Sprint, 3 Aşamalı Koşu, Ateş, RPM / Cooldown, Kol Reload, **bağımsız AK-74 Şarjör Hızı**, Hızlı Test). Play Mode'dan çıkınca `SetupSceneWeapons` üzerinden sahneye aktarılır.
- **`F9`** — [WeaponSwaySystem.cs](file:///c:/Users/perfecTR/korku/Assets/Game/Codes/Karakter/WeaponSwaySystem.cs): 2. derece yay-sönümleyici silah sallanma (Bodycam drift, CoD wrist yaw/roll, strafe tilt, jump/land, breathing; Tabanca/Pompalı/Tüfek profilleri).
- **`F10`** — [WeaponVFXManager.cs](file:///c:/Users/perfecTR/korku/Assets/Game/Codes/Karakter/WeaponVFXManager.cs): Namlu patlaması ve çarpma kıvılcım/alev ayarları.

### Temel Scriptler
- Ana karakter / silah / ateş / reload mantığı: [Karakter.cs](file:///c:/Users/perfecTR/korku/Assets/Game/Codes/Karakter/Karakter.cs)
- Kod tabanlı Playables animasyon mikseri: [WeaponAnimationSystem.cs](file:///c:/Users/perfecTR/korku/Assets/Game/Codes/Karakter/WeaponAnimationSystem.cs)
  - Hareket mantığı: `Idle` (durma) → `Walk` (`WASD`, Sprint klibi) → 3 aşamalı `Run` (`Shift+WASD`: `Prep` → `Running Loop` → `After`).
  - `Fire` veya `Reload` başlayınca devam eden koşu fazı iptal edilir; reload sırasında ateş edilirse tüm reload (animasyon + ses + şarjör objesi) iptal olur.
- Bağımsız şarjör objesi animasyonu: [WeaponMagazineReload.cs](file:///c:/Users/perfecTR/korku/Assets/Game/Codes/Karakter/WeaponMagazineReload.cs) (`!isPistol` için `animationSpeed` kol animasyonundan bağımsız çalışır).
- Kamera bakış deltası (`FPSCamera.LastLookDelta`) & imleç koruması: [Kamera.cs](file:///c:/Users/perfecTR/korku/Assets/Game/Codes/Karakter/Kamera.cs).
- Silah sesleri (ateş, kuru tetik, ayrı `_reloadAudioSource`): [WeaponAudioSystem.cs](file:///c:/Users/perfecTR/korku/Assets/Game/Codes/Karakter/WeaponAudioSystem.cs).

### Editor & Animasyon Pipeline'ı
- Blender kaynak arşivi (Masaüstü): `C:\Users\perfecTR\Desktop\Game Design\Animations\` (`Pistol\`, `Rifle\`, `Shotgun\`).
- Blender executable: `C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`.
- Proje içi FBX & `.anim` klasörü: `Assets/Game/Animations/`.
- Otomatik `.fbx` → `*_Fixed.anim` dönüştürücü: [WeaponAnimationBuilder.cs](file:///c:/Users/perfecTR/korku/Assets/Editor/WeaponAnimationBuilder.cs) ve [WeaponAnimationPostprocessor.cs](file:///c:/Users/perfecTR/korku/Assets/Editor/WeaponAnimationPostprocessor.cs).
  - Mevcut kayıtlı bir `.fbx` güncellendiğinde Unity fokuslanınca `WeaponAnimationPostprocessor` sadece değişen `.anim` dosyasını GUID koruyarak otomatik yeniden üretir (`Rifle_Idle_Fixed.anim` için `0.68s` seamless loop köprüsü dahil).
  - Animasyon ekleme / export için `.agents/skills/unity-anim-import/SKILL.md` akışını kullan.

---

## 3. Çalışma, QA ve Model Kota Kuralları

1. **Doğrulama Zorunluluğu:** Herhangi bir C# değişikliğinden sonra mutlaka `.agents/skills/unity-qa-check/scripts/qa_check.ps1` çalıştır ve çıktısını kontrol et.
2. **Dürüst Raporlama:**
   - Unity Editor odak dışındaysa yenilenmediğini açıkça belirt; "`.anim` üretildi" diye tahminde bulunma, kullanıcıya Unity penceresine tıklamasını hatırlat.
   - Tüm dosya referanslarında tıklanabilir `file:///` Markdown bağlantısı kullan (`/` ile).
3. **Model Kota Dağıtımı:**
   - Kolay / rutin tarama ve ufak düzenlemeler: **`Gemini 4 Argon`** veya **`GPT-OSS 120B`**.
   - Orta-zor C# / UI / entegrasyon: **`Claude Sonnet 5.5`** veya **`Gemini 4 Argon (High)`**.
   - Zor 3D animasyon matematiği, fizik, mimari kararlar ve bağımsız QA/Tester incelemesi: **`Claude Opus 5.5`** veya güçlü **`Gemini 4 Neon / Hydrogen`** (gereksiz tek adımlık işlerde ek alt ajan açma).
4. **Bug Avcısı & Tester Ajan (`qa-tester`):**
   - Tanım yeri: [.agents/agents/qa-tester.md](file:///c:/Users/perfecTR/korku/.agents/agents/qa-tester.md) (salt-okunur, dosyalara dokunmaz).
   - Çoklu dosya/mekanik içeren güncellemelerden veya büyük GitHub push'larından önce `qa-tester` alt ajanını çalıştır (tercihen çapraz modelle: kodu Gemini yazdıysa `Claude Sonnet/Opus` ile incelet); bulguları önem derecesine göre (**Kritik / Orta / Küçük**) raporlar. Token tasarrufu için 1-2 satırlık ufak tweakslerde çağırma.
5. **Dil ve Üslup:** Kullanıcıya samimi, net ve kısa Türkçe ("kanka") ile yanıt ver.
6. **Proaktif Öneri & Daha İyi Yöntem Kuralı:** Kullanıcı bir fikri "şu işi şöyle yap" diye istediğinde, eğer o işi daha temiz, hızlı, kaliteli veya tasarım açısından daha doğru yapmanın bir yolu biliniyorsa bunu uygulamadan önce (veya yanında) mutlaka önerip kullanıcıya sor; körü körüne ilk söylenen yola saplanma.

---

## 4. Not Alınan Kitaplar & Kaynaklar

- **Şu an okunanlar:**
  - *Blood, Sweat, and Pixels (Kan, Ter ve Pikseller)* — Jason Schreier
  - *Never Split the Difference* — Chris Voss (İngilizce)
- **Sıradakiler (Oyun Hissiyatı & Pazarlama):**
  - *Show Your Work! (İşini Göster)* — Austin Kleon *(anonim içerik paylaşımı & kitle oluşturma)*
  - *Contagious (Bulaşıcı)* — Jonah Berger *(kısa klipler & fikirlerin paylaşılabilirliği)*
  - *Game Feel* — Steve Swink *(vuruş hissi, kamera/silah tepmesi, hareket ağırlığı)*
  - *Level Up!* — Scott Rogers *(oda/bölüm tasarımı & tempo)*
  - Steam pazarlama blogu: `howtomarketagame.com` (Chris Zukowski)

---

## 5. Aktif Yapılacaklar Listesi

- **Silah, Kamera & Animasyonlar:**
  - Kamera sarsıntıları / ekran titreşimleri ve yürüyüş/aksiyon kamera hareketleri (prosedürel kod yerine **animasyonla** yapılacak).
  - Pistol Running ve Sprint kamera/el animasyonlarının birlikte revize edilmesi.
  - Tüm silah animasyonlarının baştan elden geçirilmesi ve animasyon sürelerinin ayarlanması.
  - Dual (Çift El) modu ve hâlâ ele oturtulacak silahların hizalanması.
  - Kamera sway & crosshair sway düzeltmeleri.
  - Reload'da fiziksel yere düşen şarjör + 3D fırlayan mermi kovanları.
- **Çekirdek Oynanış & Mekanikler:**
  - Door Breach (kapı tekmeleme / odaya dalma).
  - Silah Fırlatma / Gun Throw (mermi bitince veya tek tuşla silahı düşmanın kafasına fırlatıp sersemletme).
- **Gore & Düşman Sistemleri:**
  - Blender Gore Kitbash (masaüstündeki paketle yarım patlak SWAT kafası + üniformalı kopuk kol/el/bacak/ayak).
  - Gore Test Arenasında (`[F4]` + `[G]`) boyut/rotasyon/konum ince ayarları.
  - Yeni ölüm & can çekişme animasyonları (mevcut agoni sadece uzuv kopunca; normal ölümlere ayrı can çekişme).
  - *(Opsiyonel fikir)* Canlıyken mermi noktasında kıyafet oyulması + iç kemik/kafatası/beyin görünmesi (Left 4 Dead 2 tarzı).
- **Harita, Asset & Yayın:**
  - İlk 2 oynanabilir oda (Ofis → Yeraltı Sığınağı vertical slice) + 16 Aralık indiriminde ses & efekt paketlerinin entegrasyonu → anonim kısa klipler & Steam sayfası.
  - Kendi FPS modüllerini (3. parti gore/kan hariç) Asset Store paketine dönüştürme.
