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
- **Ön ölçüm (Faz 6a, 2026-12-25; asıl deney Faz 6b'de):** 100 rastgele sinüs genomu, aralık 0, erken durdurma kapalı, build, Ryzen 5 5600.
  - 6, 12, 30, 60 ve 255 yinelemede hiçbiri kararsız olmadı; bir süre devrilenler 92 ile 96 arasında.
  - Yineleme sayısı 100 genomun hepsinin sonucunu değiştiriyor. Bir neslin süresi 6'da 2,5 s, 12'de 2,7 s, 30'da 3,0 s, 60'ta 3,7 s, 255'te 9,2 s.
  - Unity, kapalı bir gövdeye atanan `solverIterations` ve `sleepThreshold` değerlerini hata vermeden yok sayıyor. Faz 4'ün uyku ayarı bu yüzden hiç uygulanmamıştı; düzeltilince 100 genomun toplam ilerlemesi değişmedi, yani önceki ölçümler geçerli.

## D2: Değerlendirme hızı

- **Varsayım:** 100 bireylik bir nesil, 15 saniyelik benzetimle 1 dakikadan kısa sürede değerlendirilir (SRS NFR-08, SDD TK-05).
- **Yöntem:** —
- **Sonuç:** —
- **Belgeye etkisi:** —
- **Ön ölçüm (Faz 4, 2026-12-25; asıl deney Faz 6'da):** 100 yaratık, tek sahne, 750 adım yaklaşık 1,7–1,9 s (Ryzen 5 5600, editör; kurulum ve fitness hesabı hariç).
- **Ön ölçüm (Faz 5, 2026-12-25; asıl deney Faz 6'da):** Gerçek `Evaluator` ile, kurulum dahil, 100 rastgele sinüs genomu (tohum 1), Ryzen 5 5600, editör, üçer koşu. Hepsi 1 dakikanın çok altında.

  | Yerleşim | K | Erken durdurma kapalı | Erken durdurma açık |
  |---|---|---|---|
  | Şerit, 20 m aralık | 100 | 1,8 s | 0,9 s |
  | Şerit, 20 m aralık | 10 | 3,4 s | 1,6 s |
  | Tek sahne, aralık 0 (hepsi aynı noktada) | 100 | 3,1 s | 1,4–1,8 s |
  | Tek sahne, aralık 0 | 10 | 3,5 s | 1,5 s |
  | Ayrı sahneler | 100 | 10,3–10,8 s | 3,0 s |
  | Ayrı sahneler | 10 | 8,3–9,8 s | 2,8 s |

  Erken durdurma rastgele genomların 94–95'ini durdurdu; evrim ilerledikçe durdurulan azalacağı için süre sol sütuna yaklaşır.

## D3: Tekrarlanabilirlik

- **Varsayım:** Aynı makine ve aynı build ile, aynı tohum aynı sonucu verir; aynı genom sahnedeki konumundan bağımsız olarak aynı fitness'ı alır (SRS NFR-01, SDD 7. bölüm).
- **Yöntem:** —
- **Sonuç:** —
- **Belgeye etkisi:** —
- **Ön ölçüm (Faz 4, 2026-12-25; asıl deney Faz 6'da):** Referans yaratık aynı süreçte iki kez çalıştırıldığında 750 adımın hepsinde konum bit düzeyinde aynı. Ayrı iki Unity sürecinde de son konum yazdırılan bütün basamaklarda aynı.
- **Ön ölçüm (Faz 5, 2026-12-25; asıl deney Faz 6'da):** Aynı genomun puanı **şerit yerleşiminde konuma bağlı**, ayrı sahnelerde değil. Erken durdurma kapalı, 750 adım.
  - 100 rastgele genom, 100 şerit: 97'sinin sonucu ayrı sahnedekinden farklı. Fitness farkı ortanca 0,002, ortalama 0,09, en çok 6,5. En iyi 10 genomun 9'u iki yerleşimde ortak.
  - Referans yaratık 100 şeritte 100 farklı sonuç veriyor: Δx −2,91 m ile +1,59 m arasında, 48 şeritte bir süre devrik, fitness −6,9 ile +1,0 arasında. Ayrı sahnelerde 100 kopyanın hepsi aynı (Δx −0,70 m).
  - Ayrı sahnelerde sonuç grup büyüklüğüne bağlı değil. Şeritte aynı şeridin sonucu grup büyüklüğüyle değişmiyor; genomun hangi şeride düştüğü değiştiriyor.
  - Bütün yaratıklar tek sahnede aynı noktaya konunca (aralık 0; birbirleriyle çarpışmıyorlar, K-27) sonuç ayrı sahnelerle bit düzeyinde aynı ve yaklaşık üç kat hızlı.
  - Biten ya da kararsız olan komşu kimsenin sonucunu değiştirmiyor.
  - Nedeni büyük olasılıkla `float` yuvarlaması: konumun son basamağı z büyüdükçe kabalaşıyor, temaslı hareket küçük farkı büyütüyor. Sınanmadı.
- **Ön ölçüm (Faz 6a, 2026-12-25; asıl deney Faz 6b'de):** Aynı makine.
  - Editör ve build aynı sonucu veriyor: 100 rastgele genomda, 6, 12 ve 60 yinelemede ilk genomun ve toplamın Δx'i bütün basamaklarda aynı.
  - 100 birey × 10 nesillik deney, üç tohumun her biriyle iki ayrı süreçte koşuldu: dosyalar süre sütunu dışında bayt bayt aynı.
  - Referans yaratık tek başına, aralık 0'da, ayrı sahnede ve 0. şeritte aynı sonucu veriyor (Δx −0,696 m).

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
