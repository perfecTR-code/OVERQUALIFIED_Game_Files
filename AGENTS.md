# OVERQUALIFIED — Proje Kuralları

Unity 6 (`6000.1.9f1`) URP birinci şahıs korku / hızlı nişancı projesi.
Repo: `perfecTR-code/OVERQUALIFIED_Game_Files` (`main`) | Ana sahne: `Assets/Scenes/SampleScene.unity`.

## 1. Dokunulmaz Kurallar
1. **`FPSWeaponSocket`:** Kullanıcı açıkça istemedikçe `Pistol_L`, `ShotGun_C` veya `AK74` üzerindeki socket offset/bone değerlerine dokunma, script ile sıfırlama. *(Kilitli AK-74 referansı ve Blender yolları gerektiğinde `.agents/skills/unity-anim-import/SKILL.md` içinde tutulmalı.)*
2. **Açık Unity Editör:** Unity açıkken asla `Unity.exe -batchmode` başlatma (`Temp/` ve `Library/` kilitlenir). `[InitializeOnLoad]` içine açılışta otomatik `OpenScene`, `SaveScene` veya Inspector/socket ezen kod koyma (`SessionState` yeniden başlatmada sıfırlanır).
3. **`PlayerPrefs` & Save Güvenliği:** `RifleAnimSpeeds_ConfigV1` (`F8`) ve `WeaponSwaySystem_ConfigV1` (`F9`) anahtarlarını silme. JSON save sınıflarına yeni alan eklerken `ImportFromJson()` içinde `0f` varsayılanına karşı koruma (`> 0.01f ? ... : fallback`) uygula.
4. **Sınıf Adı & Menüler:** `RifleAnimationTweakUI` sınıf adını koru (`SampleScene.unity` GUID bağı; AK-74 ve Pompalı sekmelerini yönetir). Canlı menüler açıkken (`WeaponSwaySystem.IsMenuOpen`, `WeaponVFXManager.IsMenuOpen`, `RifleAnimationTweakUI.IsMenuOpen`) kamera kilitlenmemeli ve ateş/sallanma tetiklenmemeli.
5. **Steam AI Beyanı Yok:** Oyuna AI üretimi görsel, ses, 3D model, texture veya animasyon koyma; yalnızca kod/prosedürel şekil, kullanıcının kendi dosyaları veya lisanslı assetler kullan.

## 2. Mimari Harita
- **Canlı Ayar Menüleri:**
  - `F8`: `Assets/Game/Codes/Karakter/RifleAnimationTweakUI.cs` (AK-74/Pompalı animasyon hızları, bağımsız AK-74 şarjör hızı, `SetupSceneWeapons` ile sahneye aktarım)
  - `F9`: `Assets/Game/Codes/Karakter/WeaponSwaySystem.cs` (2. derece yay-sönümleyici sallanma profilleri)
  - `F10`: `Assets/Game/Codes/Karakter/WeaponVFXManager.cs` (namlu/çarpma efektleri)
- **Temel Scriptler (`Assets/Game/Codes/Karakter/`):**
  - `Karakter.cs` (karakter, silah, ateş, reload)
  - `WeaponAnimationSystem.cs` (Playables mikseri: `Idle` → `Walk` → 3 aşamalı `Run`; ateş/reload koşuyu iptal eder, reload'da ateş tüm reload'ı iptal eder)
  - `WeaponMagazineReload.cs` (bağımsız şarjör objesi animasyonu)
  - `Kamera.cs` (`FPSCamera.LastLookDelta` & imleç koruması)
  - `WeaponAudioSystem.cs` (ateş, kuru tetik, `_reloadAudioSource`)
- **Animasyon Pipeline'ı:** `Assets/Game/Animations/`, `Assets/Editor/WeaponAnimationBuilder.cs`, `Assets/Editor/WeaponAnimationPostprocessor.cs` (FBX güncellenince Unity odaklanınca GUID koruyarak sadece değişen `*_Fixed.anim`'i yeniler). Yeni animasyon/export için `.agents/skills/unity-anim-import/SKILL.md` akışını kullan.

## 3. Çalışma ve Doğrulama Kuralları
1. **QA Zorunluluğu:** Her C# değişikliğinden sonra `.agents/skills/unity-qa-check/scripts/qa_check.ps1` (Roslyn) çalıştır ve çıktısını kontrol et.
2. **Dürüst Raporlama:** Unity odak dışındaysa yenilenmediğini açıkça söyle; `.anim` üretildi diye tahmin yürütme.
3. **Test Ajanı (`qa-tester`):** `.agents/agents/qa-tester.md` salt-okunurdur. Çoklu dosya/mekanik değişiklikleri ve büyük push öncesi çalıştır (Kritik/Orta/Küçük raporlar). 1-2 satırlık ufak değişikliklerde token yakmamak için çağırma.
4. **Üslup, Kısa Yanıt & Token Tasarrufu:** Kullanıcıya kısa, net ve samimi Türkçe ("kanka") yanıt ver. Teknik döküm (`duration`, `peakRot`, koordinat, bayt boyutu, `.blend`/`.fbx` listesi, gereksiz altı çizili dosya yolları) yazma; sadece ne yapıldığını ve Unity'de yapılacak adımı söyle. Daha temiz/hızlı bir yol varsa uygulamadan önce önerip sor.

## 4. Yeni / Güncel Animasyon Standardı
Yeni veya revize silah animasyonu eklerken tek seferde şunları uygula *(detay & yollar: `.agents/skills/unity-anim-import/SKILL.md`)*:
1. **Tam Aktarım:** `.blend` (Blender `5.3`, `OBJECT` modu) → `.fbx` (el + silah/şarjör parçaları ayrı) → GUID koruyarak `*_Fixed.anim`; reload değiştiyse `WeaponMagazineReload` kare oranlarını yeni kare sayısına eşitle.
2. **Kamera Eğrisi & Ayrıştırma:** Blender `Camera` hareketini `AnimCameraCurves.json`'a aktar; kamera ile kol/armature bağımsız titreşsin (`decoupleArmatureFromAnimCamera`), pozitif ileri itme (`posZ > 0`) kameranın içine girmeyecek şekilde görsel ölçekle sınırlansın.
3. **Canlı Geçiş & Hız Ayarı (`F8`):** Hız ve state arası geçiş yumuşaklığını (`Idle`/`Walk`/`Run`/`Fire`/`Reload`/iptal) sabit koda gömme; `RifleAnimationTweakUI` (`F8`) üzerinden ayarlanabilir, `PlayerPrefs` `0f`-korumalı ve son kaydedilene sıfırlanır yap.
4. **Temiz Bitiş & Döngü:** Klibin son karelerini erken fade-out ile bozma (`holdFullClipBeforeFadeOut` / temiz crossfade); döngüsel kliplerde (`Idle`/`Walk`/`Run`) uç farkını kontrol et.
