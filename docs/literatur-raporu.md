# Literatür raporu: benzer projeler nasıl yürüttü, biz neden yürütemedik

Tarih: 2026-12-26. K-42'nin altı koşusu bittikten sonra yazıldı.

## 1. Kısa cevap

**Evrim başarısız olmadı, istediğimiz şeyi yaptı. Biz yürüme değil mesafe istedik.** K-42'de altı koşunun en iyileri 13 saniyede 22–38 m gidiyor. Bunu iki bacak üstünde koşarak ya da sıçrayarak yapıyorlar, öbür bacaklar havada asılı duruyor.

Nedenler, kanıtın gücüne göre:

1. **Puan yürümeyi en iyi çözüm yapmıyor.** Mesafe ödülü sınırsız olduğu için hızlanan kazanıyor. Yürüme ise düşük hızların hareketi. (Kanıt güçlü)
2. **Dört bacağı birlikte çalıştıran hiçbir yapı yok.** Her bacağın boyu, bağlantısı ve kontrolü ayrı evriliyor: 60 bağımsız gen. Okuduğumuz makalelerde bu kurulumla ve bu bütçeyle yürüyen dört ayaklı yok. (Kanıt güçlü)
3. **Başlangıç kötü, bütçe küçük.** İlk neslin %89–90'ı devrik, koşu başına 10.000 değerlendirme var. (Kanıt orta)
4. **Gövde ve kontrolcü aynı anda değişiyor, çeşitliliği koruyan bir şey yok.** (Kanıt orta)
5. **Hareketin bedeli yok:** enerji cezası yok, frekans üst sınıra dayanıyor. (Kanıt zayıf–orta)

En ucuz ilk deney kod istemiyor: gövdeyi sabitleyip (`freeze_body: true`) yalnızca kontrolcüyü evrimleştirmek (bölüm 6).

## 2. Nasıl baktım

- 34 kaynağın tam metni (yöntem, sonuç, tartışma, ek) dört okuma ajanıyla okundu; üç kaynağın (Humphreys, Le Lidec, Mouret ve Clune) yalnızca ilgili bölümlerine bakıldı. Kaynakça bölümleri okunmadı.
- Notlardaki alıntılar bir betikle PDF metninde arandı. Bulunamayan birkaçını elle kontrol ettim: sayfa altı notuyla bölünmüş ya da OCR'da bozulmuş cümlelerdi.
- **Okunamayanlar:** Clune 2009 (HyperNEAT ile dört ayaklı yürüyüş), Clune 2011, Yosinski 2011 ve Erez 2015 (PhysX karşılaştırması). Siteleri indirmeye izin vermedi. Bu rapor onlara dayanmıyor.
- Bizim taraf: K-42'nin `individuals.csv` dosyaları, en iyi genomlar ve altı videonun kareleri. Yeni evrim koşusu yapılmadı.

## 3. Bizde gerçekte ne oluyor

![Altı koşunun en iyileri, 8. saniyeden sonra](grafikler/literatur-iki-bacak.png)

| Puan, tohum | Δx (m) | Hız (m/s) | Froude | Frekans (Hz) | Bacak boyları (m) | Ayak adımları | K-41 "yürüyor" |
|---|---|---|---|---|---|---|---|
| gövde 1 | 25,2 | 1,94 | 0,60 | 2,21 | 0,52 / 0,63 / 0,26 / 0,40 | 0/7/0/0 | hayır |
| gövde 2 | 38,0 | 2,92 | 1,34 | **3,0** | 0,58 / 0,65 / 0,32 / 0,43 | 12/20/0/0 | **evet** |
| gövde 3 | 30,7 | 2,36 | 1,10 | **3,0** | 0,44 / 0,42 / 0,50 / 0,51 | 0/1/0/0 | hayır |
| ikisi 1 | 31,3 | 2,41 | 0,99 | **3,0** | 0,36 / 0,60 / 0,34 / 0,35 | 0/0/0/1 | hayır |
| ikisi 2 | 27,4 | 2,11 | 0,91 | **3,0** | 0,45 / 0,46 / 0,38 / 0,50 | 0/0/0/0 | hayır |
| ikisi 3 | 21,9 | 1,68 | 0,46 | **3,0** | 0,56 / 0,53 / 0,31 / 0,63 | 39/0/0/38 | **evet** |

**Froude sayısı** (v² / g·bacak boyu) farklı boydaki hayvanların hızını karşılaştırmaya yarar. Fu ve ark. (2021, Tablo 3) koyun, at, köpek ve A1 robotu için şunu veriyor: yürüme 0,05–0,10, tırıs 0,30–0,61, sıçrama/koşu 1,10–1,73.

![En iyi bireyin Froude sayısı](grafikler/literatur-froude.png)

- Altı koşu da yürüme aralığının üstüne çıkıyor (5. ile 52. nesil arasında) ve son nesilde yeniden o aralığa dönen yok.
- Frekans geni beş koşuda üst sınırda (3,0 Hz). Evrim daha hızlısını da isterdi.
- Dik duran ve en az 1 m giden bireylerin yalnızca **%0,8'i** (237 / 28.859, tekrar eden elitler dahil) dört ayağıyla da en az dört adım atıyor.
- Dört ayaklı adım bir ara vardı: `gövde` tohum 3'ün 19. nesil birincisi 9,1 m'yi dört ayağıyla gitti (38/21/31/13 adım, ama kayması ilerlemesinin 1,6 katı). Daha hızlı iki bacaklılar onu eledi.
- **Bu gövde ve kontrolcü yürüyebiliyor.** Elle tasarlanan 1397 numaralı yürüyüş dört ayağıyla 16–18'er adım atıp 4,68 m gidiyor. Ama `ikisi` puanına göre yaklaşık 3,6 alıyor, sıçrayan yaratık 27,1. Yani sorun fizikte ya da kontrolcünün gücünde değil, puanda ve aramada.

**K-41 ölçütü iki yönde de yanılıyor.** Adım tanımı, ayak havadayken başka bir ayağın yerde olmasını istiyor; uçuş evresi olan hareketlerde adım sayılmıyor (`ikisi` 2: 27 m, 0 adım). Öte yandan adım başına 1,2 m giden `gövde` 2 "yürüyor" sayılıyor.

## 4. Benzer çalışmalar ne yaptı

### Bize en yakın olanlar

| Çalışma | Yaratık | Evrilen parametre | Dayatılan yapı | Değerlendirme | Sonuç |
|---|---|---|---|---|---|
| **Biz (K-42)** | 4 bacak, gövde de evriliyor | 60 | yok | 10.000 | iki bacakla koşu |
| Valsalam 2008 | 4 bacak, sabit gövde | bacak modülü 1 ya da 4 kopya | bir bacak evrilip dörde kopyalanıyor / hiçbiri | 100.000 | **kopyayla** tırıs, yan yürüyüş, sıçrama; **kopyasız** "topal hayvan" |
| Hornby 2005 (AIBO) | 4 bacak, gerçek robot | 20–21 | ayak yolu ve ayak kaldırma hazır; faz sabit ya da 2 gen | 330–630 | yan yürüyüş 10,2 m/dk; tırısta bir ayak sürünüyor |
| Nygaard 2018 | 4 bacak, 2 gövde geni | 10 | sabit yürüyüş sırası, dört bacak aynı | 64 | hazır yürüyüşün ayarı |
| Nordmoen 2019 | 4 bacak | 10 | bir bacak dörde kopyalanıyor, fazlar ve 0,25 Hz sabit | 2.510 | yürüme |
| Lee 2013 (PhysX) | 4 bacak, 9 eklem | dolaylı kodlama | düzenlilik kolay; 1,67 Hz üstü cezalı | 180 / 40.000 | 7,9 / 25,4 cm/s |
| Arnold 1997 | gövde de evriliyor, açık döngü | verilmemiş | sol-sağ çiftler | ~5.000–38.000* | **çoğu arka bacakla sıçrıyor** |
| Reil 2002 | 2 bacak | 120 | yok | 6.000 | 100 koşunun %10'u yürüyor; ritim ödülüyle %80 |
| Krčah 2008 | Sims tarzı bloklar | değişken | küçük başlangıç | en çok 30.000 | düz GA'nın %63'ü başarısız; türleşmeyle %0 |
| Jones 2023 (QWOP) | 2 bacak, açık döngü | 20–40 tuş | yok | 1.000 | rastgele başlangıç 1 m; en iyi 25/500 ile başlayınca 35 m, ama diz üstünde |

*Bizim hesabımız; tezde açıkça yazmıyor.

### Öğrenilenler

- **"Yürüme" bu alanda çoğu zaman yalnızca ilerlemek demek.** Sims (1994): "The term walking is used loosely here to indicate any form of land locomotion." Sims'in ölçütüyle biz de başardık. Dört ayaklı, adım atan bir yürüyüş daha zor bir hedef.
- **Dört ayaklıyı az bütçeyle yürütenler yürüyüşü bulmadı, ayarladı.** 10.000 değerlendirmenin altında ilerleyen dört ayaklılarda (Hornby, Nygaard 2018, Nordmoen) ayak yolu hazır, fazlar sabit ya da iki gene inmiş. Lee'nin 180 değerlendirmelik koşusu bunun dışında: yapıyı dolaylı kodlama veriyor ve hız 7,9 cm/s'de kalıyor.
- **Yapısız arama ölü bacak üretiyor.** Valsalam, simetrisiz ağlar için: "nearly all their legs appearing disabled and poorly coordinated". Bacak başına iki eklemde kopyalı sürüm yaklaşık dört kat iyi. Bizim videoların tarifi bu.
- **Bacaklar mesafe için gerekli değil.** Arnold'ın kazananları arka bacakla sıçrayıp ön bacakla destek alıyor; bizimkiler de.
- **Hız hareketi belirliyor.** Fu'da aynı robot 0,375 m/s hedefle yürüyor, 0,9'da tırıs gidiyor, 1,5'te sıçrıyor. Ödülünü açıklayan beş öğrenme/optimizasyon çalışmasının beşi de mesafe değil **hedef hız** kullanıyor.
- **Kayma bilinen bir tuzak.** Geijtenbeek (2013) evrimsel aramada "a local minimum as the result of foot sliding" gördü, kayma terimi ekledi ve hızı ayak temaslarından ölçtü. Bu tek cümlelik bir gözlem, sayısı yok.
- **Enerji cezası:** Ceza kaldırılınca ya da azaltılınca Fu'da hızlı tepinme, Yu'da sarsıntılı ve yüksek torklu hareket çıktı. Fu'nun eğitim eğrisinde enerjiyle birlikte kayma da düşüyor, ama aynı kurulumda hedef hız ve geri besleme de var; etkisi ayrıştırılmamış.
- **Yeterince uzun arama gerekiyor**, ama tek neden bütçe değil: Kriegman'ın yumuşak robotları ~10.000 değerlendirmede ilerlemeye başlamıştı (devrilmeyen gövdeler).

## 5. Neden yürümüyor: nedenler ve kanıtları

| # | Neden | Literatür | Bizim veri | Güven |
|---|---|---|---|---|
| 1 | Puan yürümeyi istemiyor | Fu, Yu, Geijtenbeek: hız hareketi belirliyor. Arnold: mesafe sıçramayı seçiyor | Froude 0,46–1,34; yürüyen 3,6, sıçrayan 27,1 puan | güçlü |
| 2 | Simetri ve bacak eşgüdümü yok | Valsalam (doğrudan karşılaştırma); az bütçeli dört ayaklılar yapı dayatıyor | dört ayaklı adım %0,8. Rastgele gövdelerin yalnızca ~%1'inde dört bacağın boyu birbirine yakın (en uzunun %10'u içinde; benzetimle hesap) | güçlü |
| 3 | Kötü başlangıç, küçük bütçe | Krčah, Jones, Reil; Lee'de 180'den 40.000'e 3 kat hız | 0. neslin %89–90'ı devrik | orta |
| 4 | Gövde ile kontrolcü birlikte değişiyor, çeşitlilik çöküyor | Cheney 2016/2018, Mertan 2024 (yumuşak robot), Krčah | çeşitlilik 0,41'den ~0,20'ye iniyor; çaprazlama bir ebeveynin bacağını öbürünün fazıyla eşleyebiliyor | orta |
| 5 | Hareketin bedeli yok | Fu, Yu: enerji; Lee: frekans cezası; Yu: çok güçlü bacak sıçratıyor (ön gözlem) | frekans 5/6 koşuda sınırda | zayıf–orta |

**1 ile 2 birlikte çözülmeli.** K-42 bireylerini yeniden puanladım. Yalnızca hız sınırı konunca birincilerin %36–42'si K-41'e göre yürüyor (`ikisi`nde %29) ve ortalama 1,1–1,3 ayak adım atıyor. Hız sınırı tek başına **yavaş ama iki bacaklı** yaratık seçiyor. Bu geriye dönük bir hesap; evrim o puanla koşsaydı başka bireyler çıkabilirdi.

### Neden olmayanlar

- **PhysX ve sürtünme:** Rudin (2021) PhysX'te, 0,5–1,25 sürtünmeyle dört ayaklı robota tırıs öğretti; Lee de PhysX kullandı. Ama onların adımı 5 ms, bizimki 20 ms.
- **Sensörsüz (açık döngü) kontrolcü:** Hornby, Nygaard, Cully ve Arnold düz zeminde açık döngüyle ilerletti. Sinir ağına geçmek tek başına çözüm olmaz.
- **Genetik algoritmanın kendisi:** Krčah'ta düz GA koşuların %37'sinde hedefe ulaştı.

## 6. Ne yapmalı

Süreler K-42'den: 100 birey × 100 nesil, koşu başına yaklaşık 14 dakika.

| Sıra | Deney | Neyi ayırır | Bedel |
|---|---|---|---|
| 1 | **Sabit gövde:** `freeze_body: true`, `ikisi` ağırlıkları, 3 tohum | Dört eşit bacakla ölü bacak kayboluyor mu? Kaybolursa sorun gövde aramasında | kod yok, ~45 dk |
| 2 | **Adım tavanı** (onaylı plan, 8a-1b) | Puan düzelince yürüme geliyor mu? | planlı |
| 3 | **Ortak bacak:** bir bacak dörde kopyalanır, fazlar iki gen (sol-sağ, ön-arka). Yaklaşık 19 gen | Neden 2'nin doğrudan sınaması | yeni genom kodu, SDD kararı |
| 4 | **Başlangıç elemesi:** 500–1000 rastgele bireyin en iyi 100'ü | Neden 3 | az kod, koşu başına ~1–2 dk |
| 5 | **Büyük bütçe:** 300 × 100, en az 5 tohum; sonra türleşme | Şans payı | koşu başına ~45 dk |

Bahara: enerji terimi, tork sınırı, daha küçük fizik adımı.

### Adım tavanı planı için

Plan literatürle uyumlu: Geijtenbeek hızı adımlardan ölçüyor, Reil'de ritim ödülü başarıyı %10'dan %80'e çıkardı. Tavan hızı da dolaylı sınırlıyor: iki bacak, 3 Hz, 13 saniye en çok 78 adım, yani 9,75 m (0,75 m/s) kazandırır. Üç risk:

1. **Hızlı tepinme.** Adım sayısı ödüllendiği için evrim 3 Hz'te kısa adıma gidebilir. Frekans üst sınırını ~1,5 Hz'e indirmek bunu zorlaştırır. İki bacağın tavanı da 4,9 m'ye iner, dört bacağın 9,75 m kalır; yani dört bacak kullanmak kazançlı olur.
2. **İki bacak kabul ediliyor.** Dört ayaklı yürüyüş isteniyorsa puan tek başına yetmeyebilir; 1. ve 3. deney gerekir.
3. **Seçim ve ölçüt aynı adım tanımını kullanıyor.** Video denetimi bu yüzden şart kalmalı.

### Ölçüt için öneri

K-41 değişmeden, yanına üç sayı raporlanabilir: kullanılan ayak sayısı, Froude sayısı ve her ayağın yerde kalma oranı. Yerde kalma oranı 0,5'in üstündeyse yürüme, altındaysa koşu sayılır (Humphreys 2023: durağan yürüyüş 0,80, yürüyen tırıs 0,60, uçuşlu tırıs 0,40).

## 7. Rapor ve sunum için

Yazılabilecek sonuç: *"Evrim 13 saniyede 22–38 m giden yaratıklar üretti, H5'in 5 m eşiği aşıldı. Ancak yaratıklar yürümek yerine iki bacakla koşuyor. Literatür bunun beklenen bir sonuç olduğunu gösteriyor: mesafe ödülü ve simetrisiz genom, dört ayaklı yürüyüşü ödüllendirmiyor."*

- **H5:** "5 m ilerleme" yürümeyi ölçmüyor. Ayak sayısı ve Froude sayısı eklenmeli.
- **FR-GA-08 (çeşitlilik):** Krčah'ın sonucu bunu bahar için öncelikli yapıyor.
- **D6 (RL):** okunan RL çalışmaları 10⁷–10⁹ adım, hedef hız ve enerji cezası kullanıyor. Aynı puanla koşulmayan bir RL–GA karşılaştırması adil olmaz.

## 8. Ne kadar emin olabiliriz

- Hiçbir makale bizim kurulumumuzun aynısını sınamıyor: bağımsız dört bacak, gövde evrimi ve sinüs kontrolcü birlikte. Neden 2 en yakın çalışmadan çıkarım.
- Valsalam'ın kontrolcüsü geri beslemeli, bacakları aynı ve 10 koşu var. Cheney ve Mertan yumuşak robotlarla çalıştı.
- Fu, Froude için kalça yüksekliğini kullanıyor, biz en uzun bacağı. Bizim sayılar bu yüzden gerçekten biraz düşük olabilir.
- Hareketin iki bacaklı olduğu videodan okundu. Her ayağın yerde kalma süresi ölçülmedi. `gövde` 1'de üçüncü bacak da yere yaklaşıyor.
- Okunan çalışmaların çoğu fizik adımını ve sürtünmeyi yazmıyor. 20 ms'lik adımın etkisi bilinmiyor.

## Kaynaklar

Ayrıntılı notlar ve sayfa numaralı alıntılar: `docs/superpowers/arastirma/` (yalnızca bu makinede).

**Bacaklı yürüyüş evrimi:** [Valsalam ve Miikkulainen 2008](https://nn.cs.utexas.edu/downloads/papers/valsalam.gecco08.pdf) · [Hornby ve ark. 2005](https://ntrs.nasa.gov/api/citations/20040171939/downloads/20040171939.pdf) · [Reil ve Husbands 2002](https://users.sussex.ac.uk/~philh/pubs/reilhusbandsIEEE.pdf) · [Nygaard ve ark. 2018](https://arxiv.org/pdf/1805.03388) · [Nygaard ve ark. 2019](https://arxiv.org/pdf/1902.04403) · [Nordmoen ve ark. 2019](https://arxiv.org/pdf/1904.03855) · [Lee ve ark. 2013](https://www.cs.swarthmore.edu/~meeden/DevelopmentalRobotics/locomote2.pdf) · [Arnold 1997](https://web.cs.dal.ca/~dirk/docs/DirkArnoldMSc.pdf) · [Cully ve Mouret 2013](https://arxiv.org/pdf/1308.3689) · [Cully ve ark. 2015](https://arxiv.org/pdf/1407.3501) · [Tarapore ve Mouret 2015](https://arxiv.org/pdf/1410.4985) · [Parker ve ark. 2026](https://arxiv.org/pdf/2609.12400) · [Jones ve ark. 2023](https://arxiv.org/pdf/2311.09234)

**Gövde ve kontrolcünün birlikte evrimi:** [Sims 1994a](https://www.karlsims.com/papers/siggraph94.pdf) · [Sims 1994b](https://www.karlsims.com/papers/alife94.pdf) · [Krčah 2008](https://gwern.net/doc/reinforcement-learning/exploration/2008-krcah.pdf) · [Lehman ve Stanley 2011](https://www.cs.swarthmore.edu/~meeden/DevelopmentalRobotics/lehman_gecco11.pdf) · [Cheney ve ark. 2016](https://meclab.w3.uvm.edu/papers/2016_ALife_Cheney.pdf) · [Cheney ve ark. 2018](https://arxiv.org/pdf/1706.06133) · [Mertan ve Cheney 2024](https://arxiv.org/pdf/2402.09231) · [Lessin ve ark. 2013](https://nn.cs.utexas.edu/downloads/papers/lessin.gecco13.pdf) · [Auerbach ve Bongard 2014](https://journals.plos.org/ploscompbiol/article?id=10.1371/journal.pcbi.1003399) · [Kriegman ve ark. 2018](https://arxiv.org/pdf/1711.07387) · [Gupta ve ark. 2021](https://arxiv.org/pdf/2102.02202)

**Ödül, arama ve fizik:** [Fu ve ark. 2021](https://arxiv.org/pdf/2111.01674) · [Yu ve ark. 2018](https://arxiv.org/pdf/1801.08093) · [Geijtenbeek ve ark. 2013](https://www.goatstream.com/research/papers/SA2013/SA2013.pdf) · [Rudin ve ark. 2021](https://arxiv.org/pdf/2109.11978) · [Ji ve ark. 2022](https://arxiv.org/pdf/2202.05481) · [Abdolhosseini ve ark. 2019](https://www.cs.ubc.ca/~van/papers/2019-MIG-symmetry/2019-MIG-symmetry.pdf) · [Lehman ve ark. 2018](https://arxiv.org/pdf/1803.03453) · [Heess ve ark. 2017](https://arxiv.org/pdf/1707.02286) · [Such ve ark. 2017](https://arxiv.org/pdf/1712.06567) · [Mania ve ark. 2018](https://arxiv.org/pdf/1803.07055) · [Mouret ve Clune 2015](https://arxiv.org/pdf/1504.04909) (bir bölümü) · [Le Lidec ve ark. 2023](https://arxiv.org/pdf/2304.06372) (bir bölümü) · [Humphreys ve ark. 2023](https://eprints.whiterose.ac.uk/201823/1/bio_gait.pdf) (bir bölümü)
