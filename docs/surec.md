# Süreç: yaratıklar zaman içinde ne yaptı

Bu belge sonucu değil yolu anlatır: hangi aşamada ne gördük, ne işe yaramadı, ne değişti. Sayıların kaynağı `bulgular.md`, kararların kaynağı `kararlar.md`. Her evrim deneyinden sonra yeni bir bölüm eklenir; eski bölümler, sonuç kötü olsa da silinmez (K-40).

## Bugünkü durum (2026-12-26)

| Soru | Cevap |
|---|---|
| Evrim puanı yükseltiyor mu? | Evet, üç tohumda da |
| Yaratık ilerliyor mu? | Evet. 10 nesilde bugünkü puanla 5,25–5,78 m, 100 nesilde cezalı puanlarla 21,9–38,0 m (13 saniyede) |
| Yürüyor mu? | Kısmen. 100 nesillik altı koşunun birinde en iyi yaratık iki ayakla yürüyor; ikisi sıçrayarak koşuyor, üçü bir ayağıyla itip öbürünü kaydırıyor. En iyilerde dört ayakla yürüyen yok |
| Uzun koşuda düzelir mi? | Hızlanıyor, ama yürümeye dönmüyor (K-42). Sürünme bitti, kayma azaldı |

## Projenin aşamaları

| Faz | Ne gördük | Ne değişti |
|---|---|---|
| 4–5 | Elle yazılmış referans yaratık ilerlemiyor, 0,70 m geri gidiyor. Aynı yaratık 20 m aralıklı şeritlerde her şeritte başka sonuç veriyor | Evrimde bütün yaratıklar aynı noktadan başlıyor (K-33) |
| 6b, D1 | Fizik çözücüsünün yineleme sayısı değişince yaratıkların sıralaması da değişiyor | Yineleme sayısı 6'dan 255'e çıktı (K-36). Referans yaratık bu ayarda takla atıp sırtüstü kalıyor |
| 6b, D3 | İlk evrim koşuları: 10 nesilde 5 m aşılıyor. Yalnızca sayılara bakınca hedef (H5) tutmuş gibi | Hareketin izlenmesi gerekti |
| 7 | Video ve temas ölçümü: üç yaratık da kayıyor, hiçbiri yürümüyor (sonradan ikisi için yanlış çıktı) | Yürüme puanı D5'ten önce denemeyle seçilecek (K-39) |
| 8a-1 | 2 cm'lik temas eşiği alçak adımı kayma saymış. Dört puanın denemesinde hiçbiri üç tohumda da yürüyüş vermedi | Temas eşiği yeni ölçülerde 5 mm (K-41). Puan seçimi kullanıcıya soruldu |
| 8a-1, K-42 | İki cezalı puan 100 nesilde 22–38 m giden, iki bacaklı koşucular üretti; ikisi de ölçütü geçmedi | Sıradaki deneme ilerlemeyi atılan adımla sınırlıyor (Faz 8a-1b) |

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

## K-42: iki cezalı puanla 100 nesil

K-39'un `gövde` ve `ikisi` koşularının devamı: aynı tohumlar, 10 yerine 100 nesil. Soru: kısa denemede puan mı kötüydü, nesil mi azdı? **Cevap: nesil eklemek hızlandırdı, yürütmedi** (sayılar: `bulgular.md` D5).

### Gövde teması cezalı

![Gövde puanının aşamaları: 9., 25., 50. ve 99. nesil](grafikler/surec-k42-torso.png)

| Tohum | Nesil 9 | Nesil 25 | Nesil 50 | Nesil 99 |
|---|---|---|---|---|
| 1 | 15,2 m, kayıyor | 18,4 m | 20,6 m, **yürüyor** | 25,2 m, kayıyor |
| 2 | 4,5 m, kayıyor | 13,9 m | 22,2 m | 38,0 m, ölçüte göre yürüyor |
| 3 | 5,2 m, **yürüyor** | 12,9 m, **yürüyor** | 20,5 m | 30,7 m, kayıyor |

- 1. ve 3. tohum yürüyüşü buldu ve kaybetti. Daha hızlı olan her değişiklik kazandı, adımların kaybolması puanı düşürmedi.
- 2. tohum ölçütü geçiyor ama buna yürüyüş demek zor: kırmızı bacak itiyor, mavi ayak yerdeyken toplam 23 m kayıyor.
- Üçünde de öbür iki bacak yere neredeyse hiç basmıyor.

### İkisi birden cezalı

![İkisi puanının aşamaları: 9., 25., 50. ve 99. nesil](grafikler/surec-k42-both.png)

| Tohum | Nesil 9 | Nesil 25 | Nesil 50 | Nesil 99 |
|---|---|---|---|---|
| 1 | 1,1 m | 17,6 m | 24,8 m | 31,3 m, sıçrayarak koşuyor |
| 2 | 2,9 m | 12,4 m | 20,3 m | 27,4 m, sıçrayarak koşuyor |
| 3 | 2,7 m | 3,8 m, **yürüyor** | 7,7 m, **yürüyor** | 21,9 m, **iki ayakla yürüyor** |

- Kayma cezası ayağı yerden kaldırttı. 9. nesilde kayma ilerlemenin 1,4–1,5 katıydı, 99. nesilde 0,12–0,43'ü.
- 1. ve 2. tohumda yaratık iki ayağı arasında sıçrıyor. Ayaklar 13 saniyede 23–40 kez basıyor, ama adım sayacı 0 ya da 1 gösteriyor: ayak havadayken öbürü de havada.
- 3. tohum en yavaşı ve tek gerçek yürüyüş: iki ayak 39 ve 38 adım atıyor, yaratık hiç havada kalmıyor.

### Popülasyon

![İkisi puanında nesil nesil dağılım](grafikler/k42-both-asama.png)

"Kayan" burada yalnızca "1 m'yi geçti ama ölçütte kaldı" demek; sıçrayanlar da içinde. Duranların yerini 15–50. nesiller arasında ilerleyenler aldı. 3. tohumda yürüyenler 87. nesilde 57'ye çıktı, son nesilde 27. Öbürleri: [gövde, dağılım](grafikler/k42-torso-asama.png), fitness eğrileri [gövde](grafikler/k42-torso-evrim.png) ve [ikisi](grafikler/k42-both-evrim.png).

### Bu bölümün sınırları

- "Sıçrıyor", "itiyor" ve "kayıyor" yalnız 99. neslin en iyileri için ölçüldü (geçici test, depoda yok). Ara nesillerdeki "yürüyor" K-41 ölçütünden, videodan değil.
- Bugünkü puan 100 nesille koşulmadı.
