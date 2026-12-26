---
trigger: model_decision
description: >-
  Kullanıcı "unuttuklarımı hatırlat", "hatırlat", "ne eksikti", "hangi asset'i
  alacaktım" veya proje yol haritasını/eksikleri sorduğunda mutlaka hatırlatılması
  gereken kayıtlı notlar, satın alınacak asset listesi ve öncelikli özellikler.
---

# Proje Yol Haritası & Unutulmayacaklar (OVERQUALIFIED)

Kullanıcı "unuttuklarımı hatırlat", "hatırlat", "asset listem neydi" veya "sırada ne var" dediğinde aşağıdaki maddeleri eksiksiz ve maddeler halinde hatırlat:

## 0. Satın Alınan Assetler (Alındı — Projede Kullanılacak!)
- **Realistic 6D Lighting Explosions Pack** *(DAVFX — URP/HDRP uyumlu)*:
  - 6 yönlü dinamik ışık alan duman/ateş shader'ı, motion vector ile pürüzsüz geçiş, ısı dalgası (heat distortion) ve hazır patlama prefabları.
  - **Kullanım:** El bombası patlaması ve patlayıcı kırmızı varillerde kullanılacak.
- **Volumetric Light Beam** *(Tech Salad / SaladGamer — URP uyumlu)*:
  - Hafif prosedürel ışık huzmesi (cone/mesh). **SD Beams** (çok hafif, gölgesiz) ve **HD Beams** (gerçek hacimsel gölge + light cookie, PC için) modları var; içinde uçuşan toz partikülü ve duvar kesişim yumuşatması bulunuyor.
  - **Kullanım:** Fenerli karanlık bölüm, iç mekân spot/tavan ışıkları ve atmosfer güçlendirme.

## 1. Satın Alınacak VFX Paketi (~22 USD)
- **Ne alınacak:** Kan izleri, mermi izleri (bullet holes), patlamalar ve namlu ağzı alevleri (muzzle flash) içeren VFX paketi.
- **Tek kritik kural:** Mutlaka **Unity 6 / URP uyumlu** olacak (eski WarFX gibi Built-in paket alınırsa yine mor materyal/shader tamiriyle uğraşılır).
- **Sonraki adım:** Paket satın alınıp projeye eklendiğinde mevcut eski WarFX efektleri yenileriyle tek tek değiştirilecek.

## 2. Başka Hangi Asset'e Para Vermeye Değer (ve Hangisine Verme)?
- **Alma:** Rastgele yeni silah veya karakter alma — eldeki 3 silah (Tabanca, Pompalı, AK-74) ve 3 SWAT tipi bir demo / vertical slice için fazlasıyla yeterli.
- **Para harcanabilecek sadece 2 yüksek etkili kalem:**
  1. **Low-Poly Modüler Mekân / Harita Paketi** *(SWAT karakterleriyle aynı tarzda)*: Oyunu "prototip" görüntüsünden "Steam'de tıklanacak gerçek oyun" görüntüsüne sıçratan asıl şey harita ve ışıklandırmadır (ör. taktik ofis / depo / otopark / bina içi kat temizleme konsepti).
  2. **Ses Paketi (SFX)** *(bazen ücretsiz kaliteli GDC paketleri bile yeter)*: FPS'te vuruş hissinin yarısı sestir — tok shotgun patlaması, net headshot "çıt/küt" sesi, düşman acı/ölüm sesi, mermi vızıltısı ve hareketli arka plan müziği.

## 3. Arkadaş Ayarları Bitirdikten Sonra Oyunda Eksik Olan 5 Şey (Öncelik Sırasıyla)
1. **Vuruş, Headshot & Öldürme Sesleri + Müzik:**
   - Düşmanı vurunca net hit sesi, kafadan vurunca ayrı tatmin edici headshot sesi, ölünce kill sesi ve çatışma temposunu yükselten (Trepang2 / ULTRAKILL / Max Payne tarzı) arka plan müziği.
2. **Oyuncu Ayar & Pause Menüsü (`ESC`) + Temiz HUD:**
   - Mouse Sensitivity (fare hassasiyeti), FOV, Ses seviyesi, Ana Menü (Oyna / Ayarlar / Çık), İngilizce `Restart Mission` ve `Last Checkpoint` / `Retry Checkpoint` seçenekleri ve debug barlarını (`[F4]..[F11]`) gerçek oynanışta gizleyebilme.
3. **Skor / Stil / Kombo Döngüsü ("Bir Tur Daha" Hissi):**
   - Kayma, Wall-Run, Tekme (Wall-Splat) ve Slow-Mo birleşiminden ekranda akan **Kombo / Stil göstergesi** (`SLIDE KILL`, `HEADSHOT`, `WALL-SPLAT`, `SLOW-MO MULTI-KILL`) ve bölüm sonu süre/skor ekranı (`S / A / B`).
4. **Düşman Mermi İzleri (Tracer) + Kalkanlı Ağır SWAT:**
   - Slow-Mo açıldığında havada belirgin izle gelen düşman mermilerini görüp kenara kayabilme.
   - Eldeki kalkanlı SWAT modelini mermiyi engelleyen ama **tekmeyle kalkanı kırılan/devrilen** özel düşman yapma.
5. **1 Adet Gerçek "Vertical Slice" Bölümü (3–5 Dakika):**
   - Gri test arenasından sonra; 3–4 odalı, kırılabilir kapılı/camlı, düzgün ışıklandırılmış tek bir gerçek baskın bölümü (hem TikTok/Shorts klipleri hem Steam demo temeli).

## 4. Sıradaki Adımlar
- Arkadaşa `PrototypeArena` üzerinden `.exe` yollayıp `F4–F10` ayarlarını yaptırmak ve `[F11]` JSON ayar dosyasını geri almak *(gerekirse build öncesi `ESC` Pause + Mouse Sensitivity / Ses menüsü eklenecek)*.
- Yeni URP VFX paketi alındığında projeye bağlayıp eski WarFX efektlerini ve prototip gore/duman izlerini profesyonel efektlerle değiştirmek.
- **Tekme Animasyonu & Sesleri:** Tekme animasyonu Blender'da kullanıcı tarafından üretilecek; ardından tekme vuruş ve ıska sesleri eklenecek.
- **Gore / Agony Sesleri:** Satın alınacak ses paketindeki (`Pro Sound Collection` — *Human Vocalizations*) can çekişme/acı/ölüm çığlıkları ve et/kemik kopma sesleri `EnemyGoreSystem` slotlarına bağlanacak.
