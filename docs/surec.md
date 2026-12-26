# Süreç: yaratıklar zaman içinde ne yaptı

Bu belge sonucu değil yolu anlatır: hangi aşamada ne gördük, ne işe yaramadı, ne değişti. Sayıların kaynağı `bulgular.md`, kararların kaynağı `kararlar.md`. Her evrim deneyinden sonra yeni bir bölüm eklenir; eski bölümler, sonuç kötü olsa da silinmez (K-40).

## Bugünkü durum (2026-12-26)

| Soru | Cevap |
|---|---|
| Evrim puanı yükseltiyor mu? | Evet, üç tohumda da |
| Yaratık ilerliyor mu? | Evet, bugünkü puanla 13 saniyede 5,25–5,78 m |
| Yürüyor mu? | Kısmen. D3'te üç tohumun ikisinin en iyisi iki bacak üstünde adım atıyor, biri gövdesini sürüklüyor. Dört ayakla yürüyen yok |
| Uzun koşuda düzelir mi? | Bilinmiyor; şimdiye kadar en çok 10 nesil koşuldu |

## Projenin aşamaları

| Faz | Ne gördük | Ne değişti |
|---|---|---|
| 4–5 | Elle yazılmış referans yaratık ilerlemiyor, 0,70 m geri gidiyor. Aynı yaratık 20 m aralıklı şeritlerde her şeritte başka sonuç veriyor | Evrimde bütün yaratıklar aynı noktadan başlıyor (K-33) |
| 6b, D1 | Fizik çözücüsünün yineleme sayısı değişince yaratıkların sıralaması da değişiyor | Yineleme sayısı 6'dan 255'e çıktı (K-36). Referans yaratık bu ayarda takla atıp sırtüstü kalıyor |
| 6b, D3 | İlk evrim koşuları: 10 nesilde 5 m aşılıyor. Yalnızca sayılara bakınca hedef (H5) tutmuş gibi | Hareketin izlenmesi gerekti |
| 7 | Video ve temas ölçümü: üç yaratık da kayıyor, hiçbiri yürümüyor (sonradan ikisi için yanlış çıktı) | Yürüme puanı D5'ten önce denemeyle seçilecek (K-39) |
| 8a-1 | 2 cm'lik temas eşiği alçak adımı kayma saymış. Dört puanın denemesinde hiçbiri üç tohumda da yürüyüş vermedi | Temas eşiği yeni ölçülerde 5 mm (K-41). Puan seçimi kullanıcıya soruldu |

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

**Düzeltme (2026-12-26):** Yukarıdaki "Ölçüldü" satırları 2 cm'lik temas eşiğiyle yazıldı. 5 mm ile (K-41): 1. tohum iki ayağıyla 37 ve 38 adım atıyor, 3. tohum 13 ve 27; ikisi de kaymıyor, alçak adım atıyor. 2. tohumun gövdesini sürüklediği doğru. Yani 3. tohumun resmi yanıltmamış, ölçüm yanıltmış.

### Bu bölümün sınırları

- Yer teması yalnızca son nesillerin en iyileri için ölçüldü. "Ölçüldü" yazmayan satırlar resimden okundu; 3. tohum resmin yanıltabildiğini gösteriyor.
- Temas ölçümünün ve bu resimleri dizen betiğin kodu depoda yok. Videolar yeniden üretilebilir: `python tools/video.py experiments/out/<koşu>/best/gen_NNNN.json`.
- Videolar `experiments/videos/`'da, yalnızca bu makinede (her biri 36 MB'a kadar).

## K-39: dört puanla 10 nesil

100 birey, 10 nesil, 3 tohum; yalnızca puan değişiyor. Amaç, yaratığa kaymayı değil yürümeyi kazandıran puanı bulmaktı. **Hiçbiri başaramadı** (ölçüt: K-41; sayılar: `bulgular.md` D5).

### Her puan neyi öğretti

Son neslin en iyileri, 1. saniyeden 14. saniyeye. Boş kareler: birey 5. saniyede ilerlemediği için durduruldu. Bugünkü puanın yaratıkları D3'ünkilerle aynı olduğu için burada yok.

![Dört puanın üçünde son neslin en iyileri](grafikler/surec-k39-son-nesil.png)

- **Gövde teması cezalı (`k39-torso`):** sürünme bitti, yerine kayak geldi. 1. tohum 5. nesilde 3,3 m'den 15,1 m'ye sıçradı: mavi ayağını kayak gibi öne kaydırıyor, öbür ayaklar itiyor. 2. tohum da mavi ayağını hiç kaldırmıyor. 3. tohum, D3'teki iki bacaklı yürüyüşü aynen buldu.
- **Kayma cezalı (`k39-slip`):** en güvenli davranış kıpırdamamak oldu. 1. tohum ayakta duruyor, 2. tohum gövdesinin üstünde oturuyor. 3. tohum gövdesini sürükleyerek ilerliyor, çünkü bu puanda gövdenin yere değmesi cezasız.
- **İkisi birden (`k39-both`):** üçü de ayakta ve ilerliyor, ama yavaş (1,1–2,9 m). 2. tohum üç ayağıyla 11'er adım atıyor; yürüyüşe en yakın dört ayaklı hareket bu, yine de bir ayağı 2 m kayıyor.

### Popülasyon

| Puan | Devrik (100 bireyde) | Duran | Kayan | Yürüyen |
|---|---|---|---|---|
| Bugünkü | 48 / 40 / 41 | 46 / 47 / 57 | 5 / 13 / 1 | 1 / 0 / 1 |
| Gövde teması cezalı | 83 / 76 / 55 | 9 / 19 / 37 | 7 / 5 / 7 | 1 / 0 / 1 |
| Kayma cezalı | 41 / 38 / 74 | 59 / 62 / 24 | 0 / 0 / 2 | 0 / 0 / 0 |
| İkisi birden | 55 / 56 / 54 | 42 / 41 / 40 | 3 / 3 / 6 | 0 / 0 / 0 |

Son nesil, tohum 1 / 2 / 3. Devrik: sürenin yarısından fazlasında devrik. Kayan: 1 m'yi geçmiş ama yürüme ölçütünü sağlamıyor. Nesil nesil: [bugünkü](grafikler/k39-base-asama.png), [gövde](grafikler/k39-torso-asama.png), [kayma](grafikler/k39-slip-asama.png), [ikisi](grafikler/k39-both-asama.png).

Devrik kalanların yerini yürüyenler değil **duranlar** alıyor. Yürüyen birey hiçbir son nesilde 1'i geçmiyor: iyi yürüyüş popülasyona yayılmadan deneme bitti.

### Bu bölümün sınırları

- 10 nesil kısa. En iyi birey koşu başına birkaç kez değişti; daha uzun koşuda ne olacağı bilinmiyor.
- "Ayağını sürüklüyor" ve "itiyor" cümleleri geçici bir testin ham ölçümünden (parça parça kayma yolu), test depoda yok. Adım sayıları ve kayma toplamları `individuals.csv`'de.
