# Bulgular

Her deneyin sonucu ve SRS/SDD'ye etkisi. Sayılar hangi makinede ölçüldüyse o makine belirtilir.

## D1: Fizik kararlılığı

- **Varsayım:** ArticulationBody ile kurulan eklemli yaratıklar kararlı çalışır (SDD TK-01, SRS FR-YF-06).
- **Yöntem:** —
- **Sonuç:** —
- **Belgeye etkisi:** —
- **Ön ölçüm (Faz 4, 2026-12-25; asıl deney Faz 6'da):** Ryzen 5 5600, Unity editörü, PlayMode testi, Ek A'nın sürücü değerleri.
  - Referans yaratık 750 adım kararlı; en büyük eğim 5,7°, ısınmadan sonra hiç havada kalmadı.
  - 100 rastgele sinüs genomunun (tohum 1) hiçbiri kararsız olmadı. Sınır 50 m/s; 3 m/s olsaydı 46'sı kararsız sayılırdı.
  - Referans yaratık ileri gitmiyor: 15 s sonunda x = −0,66 m. Bunun nedeni işaret hatası değil: Ek A'daki yürüyüş ön-arka tam simetrik (ön ve arka bacağın hedefleri her adımda birbirinin eksi işaretlisi, fark 0°), yani bir ileri yönü yok. Kayma yönü ayara göre değişiyor: 0,5 Hz'de +1,22 m, 2 Hz'de −0,14 m.
  - Simetri diz sapmasıyla bozulunca yön ortaya çıkıyor: bütün dizlerde `offset` −0,2 iken +1,52 m, +0,2 iken −0,76 m (en büyük eğim 13°). ±0,4 ve ±0,6'da işaret aynı kalıyor ama yaratık devriliyor.
  - **Sonuç çözücü yineleme sayısına çok duyarlı:** referans, varsayılan 6 yinelemede ayakta kalıyor (5,7°); 12, 30 ve 60'ta devriliyor (en büyük eğim 107–180°). Her ayar tek yaratıkla bir kez denendi, geçici bir testle; test depoda yok.
  - Çarpışma dışlanmasaydı iç içe başlayan bacaklar 12 rad'ı aşan açılara savruluyordu (K-27).

## D2: Değerlendirme hızı

- **Varsayım:** 100 bireylik bir nesil, 15 saniyelik benzetimle 1 dakikadan kısa sürede değerlendirilir (SRS NFR-08, SDD TK-05).
- **Yöntem:** —
- **Sonuç:** —
- **Belgeye etkisi:** —
- **Ön ölçüm (Faz 4, 2026-12-25; asıl deney Faz 6'da):** 100 yaratık, tek sahne, 750 adım yaklaşık 1,7–1,9 s (Ryzen 5 5600, editör; kurulum ve fitness hesabı hariç).

## D3: Tekrarlanabilirlik

- **Varsayım:** Aynı makine ve aynı build ile, aynı tohum aynı sonucu verir; aynı genom sahnedeki konumundan bağımsız olarak aynı fitness'ı alır (SRS NFR-01, SDD 7. bölüm).
- **Yöntem:** —
- **Sonuç:** —
- **Belgeye etkisi:** —
- **Ön ölçüm (Faz 4, 2026-12-25; asıl deney Faz 6'da):** Referans yaratık aynı süreçte iki kez çalıştırıldığında 750 adımın hepsinde konum bit düzeyinde aynı. Ayrı iki Unity sürecinde de son konum yazdırılan bütün basamaklarda aynı. Farklı konum ve grup büyüklüğü denenmedi.

## D4: Ayakta durma (H4)

- **Varsayım:** Evrimle, 15 s boyunca ayakta kalabilen yaratıklar elde edilir (H4; tanım için bkz. kararlar K-05).
- **Yöntem:** —
- **Sonuç:** —
- **Belgeye etkisi:** —

## D5: Yürüme (H5), sinüs ve sinir ağı karşılaştırması

- **Varsayım:** Evrimle, 15 s'de en az 5 m ilerleyen yaratıklar elde edilir (H5). Sinir ağı kontrolcüsü sinüs kontrolcüsünden iyi sonuç verir (FR-YF-09).
- **Yöntem:** —
- **Sonuç:** —
- **Belgeye etkisi:** —

## D6: RL ile GA karşılaştırması

- **Varsayım:** Pekiştirmeli öğrenme (PPO), sabit bir gövdede GA'dan daha iyi yürüyüş bulabilir. Kendi ömrü içinde öğrenme (B yolu) hesaplama açısından yapılabilir (bkz. kararlar K-07).
- **Yöntem:** —
- **Sonuç:** —
- **Belgeye etkisi:** —
