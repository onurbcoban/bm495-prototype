# SRS ve SDD Revizyon Önerileri

Belgelerin (Literatür Taraması ve Proje Planı, SRS 1.0, SDD 1.0) 6 Aralık 2026'daki incelemesinde bulunan sorunlar. Deneyler ilerledikçe bu listeye yenileri eklenecek. Deney sonuçları için bkz. `bulgular.md`, verilen kararlar için bkz. `kararlar.md`.

## Belge incelemesi (2026-12-06)

Önem sırasına göre.

1. **H4 çok kolay geçiliyor.** "Ayakta durma" yalnızca gövdenin dikeyle yaptığı açıya (60°) bakıyor. Bu tanımla yere yassı yatan, hareketsiz bir kutu da H4'ü geçer. Bir yükseklik eşiği eklenmeli (bkz. K-05). İlgili yerler: Plan 4.1 H4, SRS FR-FT-03.
2. **Mesafenin yönü ve süresi tanımsız.** "İleri yön" dünyanın +x ekseni mi, yoksa yatay düzlemdeki toplam yer değiştirme mi, belli değil. H5 "15 sn'de 5 m" diyor, fitness ise 2. saniyeden ölçüyor (yani 13 sn). Erken sonlandırmanın ayakta durma deneylerinde kapalı olması gerektiği de yazılmamış. İlgili yerler: SRS FR-FT-01, FR-FT-05, Plan H5.
3. **Çaprazlama oranı belirsiz.** Plandaki Çizelge 4.1'de "0,5 olasılıkla tekdüze çaprazlama" yazıyor: Bu, çaprazlamanın %50 ihtimalle uygulanması mı, yoksa her genin 0,5 olasılıkla ebeveynlerden birinden gelmesi mi? Ayrıca gen düzeyinde çaprazlama, bir ebeveynin gövdesiyle öbürünün kontrolcüsünü karıştırıyor; parça düzeyinde çaprazlama daha uygun olabilir. İlgili yerler: Plan Çizelge 4.1, SDD 5.3.
4. **Kesikli genlerin mutasyonu tanımsız.** Gauss mutasyonu (SDD Eş. 5.3) yalnızca sürekli genler için çalışır; parçanın bağlandığı yüz ve eklem ekseni gibi kesikli genler için bir tanım yok. Ayrıca SDD Ek A'daki örnek genomda birimler karışık: genlik ve açı sınırları derece, faz radyan.
5. **Fizik çalıştırma tasarımı.** `Time.timeScale` ile hızlandırma yerine fizik adımlarını elle ilerletmek (`Physics.Simulate`) önerildi (bkz. K-02). Fizik katmanlarıyla ayırmak 32 katman sınırına takılıyor (bkz. K-03). İlgili yerler: SDD TK-05, TK-08, 4.2.
6. **Hesaplama bütçesi belirtilmemiş.** 5 yapılandırma × 5 tekrar × 300 nesil = 7.500 nesil eder; nesil başına 1 dakikayla (NFR-08) bu, tek makinede 125 saate kadar çıkar. Bu rakam plana yazılmalı.
7. **Küçük notlar:**
   - SRS 2.3'teki "önce geçici dosyaya yaz, sonra adını değiştir" kuralının bir gereksinim kimliği yok; bu yüzden TK-09 bir gereksinime bağlanamıyor.
   - Eklem sürücüsünün sertlik ve sönüm değerleri her yaratık için aynı; kütlesi çok farklı parçalarda kararsızlığa yol açabilir.
   - Parça sayısı değişen genomlarda (ikinci aşama) çeşitlilik ölçüsü olan Öklid uzaklığı tanımsız kalıyor.
   - SDD'nin Çizelge 2.1'i literatür taramasını ve proje planını iki ayrı belge gibi gösteriyor; ikisi tek belge.
8. **Takvim.** Plandaki Çizelge 4.3'e göre G5 sonunda (6 Aralık) İP1 ve İP2'nin bitmiş, İP3'ün de yarıya gelmiş olması gerekiyordu. Kod tarafında yaklaşık 4–6 hafta gerideyiz.

## Diyagramlar

- **Şekil 1.1 (SRS, seviye 1 veri akış diyagramı):** Ara kayıt (checkpoint) için bir veri deposu yok, oysa FR-DY-05 bunu istiyor. Görselleştirme süreci genomu D2'den alıyor ama "Yaratık ve fizik" süreciyle bağlantısı yok; SDD ise oynatmayı MOD-YF üzerinden yapıyor.
- **Şekil 1.2 ve 4.2 (aktivite diyagramı):** En iyi genom yalnızca döngü bittikten sonra kaydediliyor; FR-DY-03 her neslin en iyi genomunun kaydedilmesini istiyor. Nesil başına ara kayıt adımı da eksik.
- **Şekil 4.3 (sıralama diyagramı):** Fizik adımlarını hangi modülün ilerlettiği gösterilmemiş. K-02'ye göre bu döngüyü MOD-DY sürmeli.
- **Şekil 4.1 ve Çizelge 4.1 (SDD):** MOD-FT şekilde «Unity» diye etiketlenmiş, çizelgede "kısmen" yazıyor. Metinde açıklanmış; küçük bir tutarsızlık.

## Tasarım sırasında bulunanlar

1. **Erken durdurma, ilerlemeyi cezalandırıyor (2026-12-25).** SDD 5.4'e göre 5. saniyede durdurulan bireyin puanı o ana kadarki ölçümlerle hesaplanıyor. w₁ = 0,5 iken 2. saniyede devrilip hiç ilerlemeyen birey −1,5, devrilip 0,2 m ilerleyen ve bu yüzden durdurulmayan birey −6,3 alıyor. Öneri: durdurulan birey kalan süreyi son hâliyle geçirmiş sayılsın (bkz. K-23). İlgili yerler: SRS FR-FT-05, SDD 5.4.
2. **Yaratıkları ayırmak için tek katman yeter (2026-12-25).** SDD TK-05 yaratıkları fizik katmanlarıyla ayırıyor; yaratık başına bir katman 32 sınırına takılır. Bütün yaratıklar tek ortak katmanda durup o katmanla çarpışmayı dışlarsa sınır sorun olmuyor. Aynı kural bir yaratığın kendi parçalarının çarpışmasını da kapatır; bu da belgeye yazılmalı (bkz. K-27).
3. **"Havada" tanımı (2026-12-25).** Prototipte `t_havada`, hiçbir parça zemine 0,02 m'den yakın değilken artıyor. SDD'nin kendi tanımı kontrol edilmedi; yoksa ya da yalnızca ayaklara bakıyorsa bu tanım yazılmalı (bkz. K-28).
4. **Çözücü ayarı belgede yok (2026-12-25, D1).** Yaratıklar kararlı çalışıyor, ama hangi yaratığın iyi olduğu fizik çözücüsünün yineleme sayısına bağlı: 6 ile 255 yinelemenin fitness sırası yalnızca 0,30–0,32, 60 ile 255'inki 0,66–0,69 uyuşuyor (1 = aynı sıra; değerleri, devrilip yatan yaratıkların kendi aralarındaki önemsiz sırası da düşürüyor). Öneri: SDD fizik adımının yanına çözücü türünü (PGS) ve yineleme sayısını (255) yazsın; H4 ve H5 "bu ayarla" diye sınansın; en iyi yaratık en az bir başka ayarda da denensin (bkz. K-36). İlgili yerler: SDD TK-01, SRS NFR-01, Plan H4 ve H5.
5. **Puan yaratığın sahnedeki yerine bağlı (2026-12-25, D3).** 20 m aralıklı şeritlerde aynı genom başka şeritte başka sonuç verebiliyor: 300 rastgele genomun 291'inin ölçümleri, 257'sinin puanı değişti. Puan farkı 136'sında 0,01'den büyük, en çok 6,4. Bütün yaratıklar aynı noktadan başlatılınca (birbirleriyle çarpışmıyorlar) sonuç ayrı fizik sahneleriyle birebir aynı ve 3,3 kat hızlı. Öneri: SDD TK-05 bu yerleşimi yazsın (bkz. K-33). İlgili yerler: SDD TK-05 ve 7. bölüm, SRS NFR-01.
6. **NFR-08 ve hesaplama bütçesi (2026-12-25, D2).** 100 yaratıklık bir nesil erken durdurma kapalıyken 9–11,5 s sürüyor; sınır 60 s. İlk listenin 6. maddesindeki 7.500 nesil, ölçülen en yavaş nesille bile 125 saat yerine yaklaşık 24 saat tutar (Ryzen 5 5600, sinüs kontrolcüsü; sinir ağı ölçülmedi). Grup büyüklüğü [K] = 100 yazılabilir; [X]'in tanımı belgede kontrol edilmeli. İlgili yerler: SRS NFR-08, SDD TK-05, Plan.
7. **Yürüme puanı sürünmeyi yürümeden ayırmıyor (2026-12-25, D3'ün yaratıkları).** 10 nesil sonunda üç tohumun en iyi yaratığı da H5'in 5 m'sini geçti, ama biri gövdesini yerde sürükleyerek (`bulgular.md` D5; önce "üçü de" yazıyordu, 2026-12-26'da ölçüm düzeltildi, K-41). Gövde teması cezalandırılınca evrim bu kez bir ayağını kaydırmayı buldu (13 saniyede 15 m). Kayma da cezalandırılıp 100 nesil koşulunca kayma azaldı, ama üç tohumun ikisinde iki bacakla sıçrayan koşucular çıktı (K-42); 5 m eşiği ilerlemeyi ölçüyor, yürümeyi değil. SDD Eş. 5.4 yalnızca ilerlemeye, 60°'yi aşan eğime ve havada kalmaya bakıyor. Öneri: H5'in "yürüme"si tanımlansın; en azından gövdenin yere değmesi devrilme gibi cezalandırılsın ya da H5'te ayrıca raporlansın. Karar D5'ten önce verilmeli. İlgili yerler: Plan H5, SRS FR-FT-01, SDD Eş. 5.4.
