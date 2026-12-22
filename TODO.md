# OVERQUALIFIED — Aktif Yapılacaklar Listesi

## Silah, Kamera & Animasyonlar
- [ ] Kamera sarsıntıları / ekran titreşimleri ve yürüyüş-aksiyon kamera hareketleri (prosedürel kod yerine **animasyonla** yapılacak).
- [ ] Tüm silah ateş animasyonları ve tüm state'ler (sağ tek el, sol tek el, çift el vb.) için kamera titreşimi/hareketi — iki elli tabanca ateş animasyonundaki gibi kullanıcıdan 0. frame'den kalkış/pik/dönüş kare bilgileri alınarak frame-by-frame uygulanacak.
- [ ] Pistol Running ve Sprint kamera/el animasyonlarının birlikte revize edilmesi.
- [ ] Tüm silah animasyonlarının baştan elden geçirilmesi ve animasyon sürelerinin ayarlanması.
- [ ] **Tek Elli Shotgun (Sağ & Sol) Ateş Animasyonu & Kamera Tepmesi:** Aşırı titreşim olmayacak; ateş anında sert/belirgin şekilde yukarı kalkacak (güçlü tepme), ardından yavaş yavaş aşağı inip toparlanacak şekilde çok daha sade tutulacak.
- [ ] **Dual Wield (Çift Silah) Modu — Sol El Çift Elli Reload Animasyonu:** Çift silah modunda sol eldeki silah için özel çift elli reload animasyonu hazırlanıp entegre edilecek.
- [ ] **Sol Tabanca (`Dual_Pistol`) Ele Oturtma:** Sol el 2 elli reload ve sol el tutuşlarında `Dual_Pistol` pozisyon/açısını `hand_L.L` kemiğine Blender animasyonundaki gibi tam oturtma.
- [ ] Dual (Çift El) modu ve ele oturtulacak kalan silahların hizalanması.
- [ ] Kamera sway & crosshair sway düzeltmeleri.
- [ ] Reload'da fiziksel yere düşen şarjör + 3D fırlayan mermi kovanları.

## Kamera Shake Eksikler Listesi
- [ ] **Pistol (2 El):** `Running`/`Sprint` el ve kamera revizesi *(Fire, Reload, Equip, Unequip, Idle_Soft tamam)*.
- [ ] **Pistol (Sağ Tek El):** `Idle` *(Fire, Equip, Unequip, RunPrep, RunAfter tamam; Reload artık 2 elli)* .
- [ ] **Pistol (Sol Tek El):** `Idle` *(animasyon + shake)* *(Equip, Unequip, Fire tamam; Reload artık 2 elli)*.
- [ ] **Rifle / AK-74 (2 El):** `Idle`, `Fire`, `Reload` *(revize + shake)*, `Equip/Unequip`, `Walk (Sprint)`, `RunPrep`, `Run`, `RunAfter`.
- [ ] **Rifle / AK-74 (Sağ Tek El):** `Idle`, `Fire`, `Equip/Unequip` *(Reload artık 2 elli)*.
- [ ] **Rifle / AK-74 (Sol Tek El):** `Idle`, `Fire`, `Equip/Unequip` *(Reload artık 2 elli)*.
- [ ] **Shotgun (2 El):** `Idle (Hold)`, `Fire`, `Reload` *(PrepBefore / Insert / PrepAfter)*, `Equip/Unequip`, `Walk (Sprint)`, `RunPrep`, `Run`, `RunAfter`.
- [ ] **Shotgun (Sağ Tek El):** `Idle (Hold)`, `Fire` *(sade yukarı tepme + yavaş iniş revizesi)*, `Equip/Unequip` *(Reload artık 2 elli)*.
- [ ] **Shotgun (Sol Tek El):** `Idle (Hold)`, `Fire` *(sade yukarı tepme + yavaş iniş revizesi)*, `Equip/Unequip` *(Reload artık 2 elli)*.
- [ ] **Ortak Dual Wield Walk / Sprint:** İki silah tutulduğunda silahtan bağımsız tek ortak hareket & kamera shake *(silah permütasyonu yok)*.
- [ ] **Ortak Dual Wield Running (Prep / Loop / After):** İki silah tutulduğunda silahtan bağımsız tek ortak koşu & kamera shake *(silah permütasyonu yok)*.
- [ ] **Turret (Ekstra):** `Turret_Equip` & `Turret_Unequip` *(taret eklendiğinde)*.

## Çekirdek Oynanış & Mekanikler
- [ ] Door Breach (kapı tekmeleme / odaya dalma).
- [ ] Silah Fırlatma / Gun Throw (mermi bitince veya tek tuşla düşmana fırlatıp sersemletme).
- [ ] **Pause / Görev Menüsü (İngilizce Seçenekler):** Menüye `Restart Mission` ve `Last Checkpoint` / `Retry Checkpoint` (checkpoint'e dönüş) seçenekleri eklenecek.

## Gore & Düşman Sistemleri
- [ ] Blender Gore Kitbash (yarım patlak SWAT kafası + üniformalı kopuk kol/el/bacak/ayak).
- [ ] Gore Test Arenasında (`[F4]` + `[G]`) boyut/rotasyon/konum ince ayarları.
- [ ] Yeni ölüm & can çekişme animasyonları (normal ölümlere ayrı agoni).
- [ ] *(Opsiyonel)* Canlıyken mermi noktasında kıyafet oyulması + iç kemik/kafatası/beyin görünmesi (L4D2 tarzı).

## Harita, Asset & Yayın
- [ ] Oda Oda / Bölge Bazlı Optimizasyon (`RoomZone`): Her oda için `RoomRoot` konteyneri (ceset/gore/decal parent'ı), 2 oda geride kalan odanın otomatik kapatılması/temizlenmesi ve kapalı odalar için Unity Occlusion Culling bake.
- [ ] İlk 2 oynanabilir oda (Ofis → Yeraltı Sığınağı vertical slice).
- [ ] 16 Aralık indiriminde alınan ses & efekt paketlerinin entegrasyonu.
- [ ] Anonim kısa klipler & Steam sayfası hazırlığı.
- [ ] Kendi FPS modüllerini (3. parti gore/kan hariç) Asset Store paketine dönüştürme.
