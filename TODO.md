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
- [ ] *(Opsiyonel)* Wolfenstein tarzı yürüme/koşu/sprint animasyonlarını ve ayak basma anına (topuk vuruşuna) senkronize kamera iniş-çıkış animasyonlarını baştan revize etme.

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
- [ ] **Dual Wield (Çift El) — Sadece Sol Silah Reload Akışı:** Sağ eldeki silahın şarjörü full iken sadece sol silahı reload etmek gerekiyorsa; sağ silaha unequip animasyonu oynatılacak, sol silah çift elle reload edilecek, ardından sağ silah ya equip animasyonuyla ya da animasyonsuz geri çekilecek.
- [ ] **Auto Reloading (Otomatik Reload):** Şarjördeki mevcut mermi sayısı `0`'a ulaştığında silah otomatik reload edilecek *(Ayarlar menüsüne açıp kapatma seçeneği eklenecek)*.
- [ ] **El Bombası (Grenade) Mekaniği:** Hızlı aksiyonu bozmadan bomba atma *(tek elde sol elle hızlı atış; çift elde sol eli anlık bırakıp hızlıca fırlatma animasyonu)* + bomba modeli ve `Realistic 6D Lighting Explosions` patlama efekti.
- [ ] **Patlayıcı Kırmızı Variller:** Ateş edince `Realistic 6D Lighting Explosions` ile patlayan ve çevresindeki düşmanları savuran/hasar veren variller.

## Gore & Düşman Sistemleri
- [ ] Blender Gore Kitbash (yarım patlak SWAT kafası + üniformalı kopuk kol/el/bacak/ayak).
- [ ] **Kask Uçma Efekti (SWAT Botları):** Botlara kask eklenecek; kafası vurulunca / patlayınca kask fizikle havaya uçacak *(asset alınıp oyuna uygulanacak)*.
- [ ] **Max Payne 2 Tarzı Ceset Yere Düşme & Şok Efekti:** Ragdoll cesetler (gövde/kol/bacak) yere çarptığında uzuv başına ayrı tok düşme sesi + yerde hafif toz/şok dalgası efekti.
- [ ] **Ragdoll Kol-Gövde İç İçe Geçme (Clipping) Çözümü:** Cesetler yere devrildiğinde kolların vücudun içine girmesini önleme *(joint açı limitleri / collider ayarı)*.
- [ ] Gore Test Arenasında (`[F4]` + `[G]`) boyut/rotasyon/konum ince ayarları.
- [ ] **Ölüm & Yerde Can Çekişme (Agony) Animasyonlarını Çeşitlendirme:** Normal ölümlere ayrı agoni + birden fazla farklı yerde can çekişme varyasyonu.
- [ ] *(Opsiyonel)* Canlıyken mermi noktasında kıyafet oyulması + iç kemik/kafatası/beyin görünmesi (L4D2 tarzı).

## Harita, Asset & Yayın
- [ ] Oda Oda / Bölge Bazlı Optimizasyon (`RoomZone`): Her oda için `RoomRoot` konteyneri (ceset/gore/decal parent'ı), 2 oda geride kalan odanın otomatik kapatılması/temizlenmesi ve kapalı odalar için Unity Occlusion Culling bake.
- [ ] İlk 2 oynanabilir oda (Ofis → Yeraltı Sığınağı vertical slice).
- [ ] **Volumetric Fog:** URP uyumlu Volumetric Fog asset'i alınıp sahnelere / atmosfer ışıklandırmasına entegre edilecek.
- [ ] **Fenerli Karanlık Bölüm:** Sahip olduğun `Volumetric Light Beam` *(Tech Salad)* ile fener huzmeli, karanlıkta düşman avlanan özel bölüm.
- [ ] **Satın Alınan Assetlerin Entegrasyonu:** `Volumetric Light Beam` *(Tech Salad)* ve `Realistic 6D Lighting Explosions Pack` *(DAVFX)* projeye eklenip ilgili sahne/prefablara bağlanacak.
- [ ] **Night Vision (Gece Görüşü) Bölümü:** Yeşil kaliteli NVG ekran efekti *(URP post-processing / shader)* ile karanlıkta oynanan ve NVG'nin elde edildiği ayrı bölüm.
- [ ] 16 Aralık indiriminde alınan ses & efekt paketlerinin entegrasyonu.
- [ ] Anonim kısa klipler & Steam sayfası hazırlığı.
- [ ] Kendi FPS modüllerini (3. parti gore/kan hariç) Asset Store paketine dönüştürme.
