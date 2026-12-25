# Süreç: yaratıklar zaman içinde ne yaptı

Bu belge sonucu değil yolu anlatır: hangi aşamada ne gördük, ne işe yaramadı, ne değişti. Sayıların kaynağı `bulgular.md`, kararların kaynağı `kararlar.md`. Her evrim deneyinden sonra yeni bir bölüm eklenir; eski bölümler, sonuç kötü olsa da silinmez (K-40).

## Bugünkü durum (2026-12-26)

| Soru | Cevap |
|---|---|
| Evrim puanı yükseltiyor mu? | Evet, üç tohumda da |
| Yaratık ilerliyor mu? | Evet, 13 saniyede 5,25–5,78 m |
| Yürüyor mu? | **Hayır.** Bir ayağını ya da gövdesini yerde kaydırıyor, bir bacağıyla itiyor |
| Uzun koşuda düzelir mi? | Bilinmiyor; şimdiye kadar en çok 10 nesil koşuldu |

## Projenin aşamaları

| Faz | Ne gördük | Ne değişti |
|---|---|---|
| 4–5 | Elle yazılmış referans yaratık ilerlemiyor, 0,70 m geri gidiyor. Aynı yaratık 20 m aralıklı şeritlerde her şeritte başka sonuç veriyor | Evrimde bütün yaratıklar aynı noktadan başlıyor (K-33) |
| 6b, D1 | Fizik çözücüsünün yineleme sayısı değişince yaratıkların sıralaması da değişiyor | Yineleme sayısı 6'dan 255'e çıktı (K-36). Referans yaratık bu ayarda takla atıp sırtüstü kalıyor |
| 6b, D3 | İlk evrim koşuları: 10 nesilde 5 m aşılıyor. Yalnızca sayılara bakınca hedef (H5) tutmuş gibi | Hareketin izlenmesi gerekti |
| 7 | Video ve temas ölçümü: üç yaratık da kayıyor, hiçbiri yürümüyor | Yürüme puanı D5'ten önce denemeyle seçilecek (K-39) |

## D3: 10 nesillik ilk evrim

100 birey, 10 nesil, 3 tohum, sinüs kontrolcü. İlerleme, ilk 2 saniyelik ısınmadan sonraki 13 saniyede ölçülür.

### Popülasyon

| Nesil | Devrik kalan (100 bireyde) | 1 m'den fazla ilerleyen | En iyi puan |
|---|---|---|---|
| 0 | 89 / 90 / 89 | 2 / 1 / 3 | 0,06 / 1,81 / 3,15 |
| 3 | 82 / 89 / 80 | 5 / 6 / 8 | 5,68 / 1,81 / 3,15 |
| 6 | 68 / 70 / 62 | 7 / 10 / 7 | 5,68 / 1,81 / 5,25 |
| 9 | 48 / 40 / 41 | 7 / 16 / 8 | 5,68 / 5,77 / 5,25 |

Hücreler: tohum 1 / 2 / 3. "Devrik kalan": 13 saniyenin yarısından fazlasında devrik sayılan birey; erken durdurulan birey durduğunda devrikse kalan süre de devrik sayılır.

Popülasyondaki en belirgin değişim **devrilmemek**: devrik kalanlar yaklaşık yarıya iniyor. 1 m'yi geçenler ise son nesilde bile azınlıkta. Nesil eğrileri: [d3-evo-evrim.png](grafikler/d3-evo-evrim.png).

### En iyi yaratığın aşamaları

Yalnızca en iyinin değiştiği nesiller gösterilir; aradaki nesillerde en iyi aynı kalır. Satırlar aynı yaratığın öğrenmesi değildir: her satır başka bir genomdur, gövde ölçüleri de evrilir. Kırmızı çizgi başlangıç noktasıdır.

**Tohum 1: oturuyor → bacaklarını açıp ilerliyor → bir ayağını kaydırıyor**

![Tohum 1'in aşamaları](grafikler/surec-d3-tohum-1.png)

- Nesil 0: gövdenin arkası yerde, neredeyse hiç ilerlemiyor (0,06 m); 5. saniyede erken durduruldu.
- Nesil 1: gövde yerden kalkmış görünüyor, 3,25 m.
- Nesil 3: 5,68 m. **Ölçüldü:** mavi ayak sürenin %99,7'sinde yerde ve 0,45 m/s ile kayıyor, kırmızı bacak itiyor.

**Tohum 2: gövdesini sürüklüyor → ayağa kalkıyor ama devriliyor → yine gövdesini sürüklüyor, daha hızlı**

![Tohum 2'nin aşamaları](grafikler/surec-d3-tohum-2.png)

- Nesil 0: gövde yerde görünüyor, 1,81 m.
- Nesil 7: önce bacaklarının üstünde, sonra öne yatıyor; 3,61 m, 1,18 s devrik.
- Nesil 9: 5,78 m. **Ölçüldü:** gövde sürenin %100'ünde yerde. Bugünkü puan hızlı sürünmeyi ödüllendiriyor.

**Tohum 3: bacakları açık ilerliyor → yürüyor gibi görünüyor, ama kayıyor**

![Tohum 3'ün aşamaları](grafikler/surec-d3-tohum-3.png)

- Nesil 0: 3,15 m; rastgele üretilmiş ilk nesilden çıktı.
- Nesil 5: 5,25 m. Resimde dört ayaklı yürüyüşe benziyor. **Ölçüldü:** mavi ayak sürenin %100'ünde yerde ve 0,42 m/s ile kayıyor, iki ayak yere hiç değmiyor.

### Bu bölümün sınırları

- Yer teması yalnızca son nesillerin en iyileri için ölçüldü. "Ölçüldü" yazmayan satırlar resimden okundu; 3. tohum resmin yanıltabildiğini gösteriyor.
- Temas ölçümünün ve bu resimleri dizen betiğin kodu depoda yok. Videolar yeniden üretilebilir: `python tools/video.py experiments/out/<koşu>/best/gen_NNNN.json`.
- Videolar `experiments/videos/`'da, yalnızca bu makinede (her biri 36 MB'a kadar).

## Sıradaki bölüm: yürüme puanı ve D5 (Faz 8a)

Yeni temas ve kayma ölçüleri her bireye yazılınca aynı tablo "devrik / kayan / yürüyen" diye bütün popülasyon için, her nesilde çıkarılabilir.
