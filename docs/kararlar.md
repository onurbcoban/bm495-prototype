# Kararlar

Her kararın tarihi, kendisi, gerekçesi ve değerlendirilen alternatifleri. Bir karar değişirse eski kayıt silinmez; yeni bir kayıt eklenir ve eskisine atıf yapılır.

## K-01: Tek Unity projesi, iki katman (2026-12-06)

- **Karar:** Genom, GA, kontrolcü matematiği, fitness ve dosya işlemleri, Unity'ye bağımlı olmayan `Evo.Core` assembly'sinde durur ve EditMode testleriyle sınanır. Fizik ve deneyler aynı projede, ayrı assembly'lerde (`Evo.Sim`, `Evo.Runner`) yer alır.
- **Neden:** SDD'deki TK-06 kararını ilk günden doğrular; senkron tutulacak ikinci bir proje olmaz.
- **Alternatifler:** Ayrı bir .NET kütüphanesi (testler Unity'siz ve daha hızlı çalışır, ama DLL kopyalamak ve sürüm uyumu derdi var). Her şeyi MonoBehaviour'larda toplamak (en hızlı başlangıç, ama ölçümlere güvenilmez ve kod temel olarak kalamaz).

## K-02: Fizik adımlarını elle ilerletmek (2026-12-06)

- **Karar:** Evrim ve deneylerde `Physics.simulationMode = SimulationMode.Script` kullanılır; adımlar `Simulate(0.02f)` ile elle ilerletilir. SDD'deki `Time.timeScale` ile hızlandırma kullanılmaz.
- **Neden:** Adımlar kare hızından bağımsız olur; ekransız çalışmada daha hızlıdır ve sonuçlar daha kolay tekrarlanır.
- **Alternatifler:** `Time.timeScale` ile hızlandırma (SDD 4.2). Her karede çalışacak fizik adımı sayısı sınırlı olduğu için hızlanma da sınırlı kalır.
- **SDD'ye etkisi:** Şekil 4.3'teki fizik döngüsünü MOD-DY sürmeli.

## K-03: Yaratıkları ayrı şeritlere yerleştirmek (2026-12-06)

- **Karar:** Aynı nesildeki yaratıklar tek bir sahnede, 20 m arayla ayrı şeritlerde benzetilir; çarpışmaları önlemek için fizik katmanları kullanılmaz. Her yaratığın kendi `PhysicsScene`'inde benzetildiği alternatif, D2 deneyinde bununla karşılaştırılacak.
- **Neden:** 15 saniyede 20 m'ye ulaşılamaz, bu yüzden katmana gerek kalmaz ve Unity'nin 32 katman sınırı sorun olmaz.
- **Alternatifler:** Fizik katmanlarıyla ayırmak (SDD TK-05); grup büyüklüğü 32 katman sınırına takılır. Ayrı fizik sahneleri; konumdan bağımsız sonuç verir ama daha yavaş olabilir (D2 ve D3 karar verecek).
- **Güncelleme (2026-12-25):** Katman kullanılmaması kararı K-27 ile değişti: bütün yaratıklar tek ortak katmanda ve birbirleriyle çarpışmıyor. Şerit yerleşimi geçerli.

## K-04: Sabit gövde şablonu (2026-12-06)

- **Karar:** Prototipte tek bir gövde şablonu kullanılır: bir gövde parçası ve her biri 2 parçalı 4 bacak (9 parça, 8 dönel eklem). Yalnızca sürekli değerler evrimleşir; bağlanılan yüz ve eklem ekseni sabit.
- **Neden:** Kesikli genlerin (yüz, eksen) nasıl mutasyona uğrayacağı belgelerde tanımlı değil. Bu soru prototipte erteleniyor.
- **Alternatifler:** SDD'deki serbest ağaç genomu (kesikli genler için mutasyon tanımı gerekir); yönlü çizge genomu (FR-GN-06, ikinci aşama).

## K-05: H4'ün tanımını sıkılaştırmak (2026-12-06)

- **Karar:** Bir yaratık ancak gövdenin dikeyle yaptığı açı 60°'den küçükse **ve** gövde merkezinin yüksekliği başlangıç yüksekliğinin en az %50'siyse "ayakta" sayılır.
- **Neden:** Belgelerdeki tanım yalnızca açıya baktığı için, yere yassı yatan hareketsiz bir kutu da H4'ü geçiyordu.
- **Alternatifler:** Kök parçanın zemine hiç değmemesi şartı. Daha katı, ama bazı gövde biçimlerini haksız yere eleyebilir.
- **SRS'ye etkisi:** H4 ve FR-FT-03'ün tanımı revize edilmeli (D4 sonucuyla birlikte).

## K-06: Prototipte üç tohum (2026-12-06)

- **Karar:** Her deney 1, 2 ve 3 tohumlarıyla, yani üç kez tekrarlanır. Proje planında beş tekrar öngörülmüştü.
- **Neden:** 4 haftalık prototipin hesaplama bütçesi. Bahar döneminde beş tekrara dönülecek.
- **Alternatifler:** Beş tohum (planda yazan); deney süresini yaklaşık %70 artırır.

## K-07: RL için A yolu (2026-12-06)

- **Karar:** Elle tasarlanmış sabit bir gövde, bir yandan ML-Agents PPO ile, bir yandan da GA ile (sinir ağı kontrolcüsü) eğitilir; mesafe, benzetim adımı ve gerçek süre karşılaştırılır. A iyi giderse B'ye, kötü giderse C'ye geçilir.
- **Neden:** RL'nin daha iyi yürüyüş bulup bulamadığını sınar. Ayrıca yaratığın kendi ömrü içinde öğrenmesinin (B yolu) maliyetini hesaplamaya yarayacak rakamları verir.
- **Alternatifler:** B: Gövde evrimi ve her gövdenin kontrolcüsü için RL (hibrit). Kişisel bilgisayarlarla ve 4 haftada gerçekçi değil. C: RL'yi bahara bırakmak.

## K-08: Unity sürümü ve depo yapısı (2026-12-06)

- **Karar:** Unity 6000.6.12f1 kullanılır. Depo `bm495-prototype-onur` adıyla GitHub'da tutulur. `bitirme-dokumanlar/` ve yapay zekâ tasarım ve planları (`docs/superpowers/`) depoya girmez; `CLAUDE.md` ve ekip için yazılan belgeler girer.
- **Neden:** Kurulu olan sürüm. Bitirme belgeleri zaten ayrı paylaşılıyor; planlar yalnızca bu prototipin yürütülmesi için.
- **Açık:** Ekibin ortak kullanacağı Unity sürüm numarası.

## K-09: Geliştirme araçları (2026-12-06)

- **Karar:** VS Code'da C#, C# Dev Kit ve Unity eklentileri kullanılır (kurulu). Unity'nin resmî Claude eklentisi (`Unity-Technologies/unity-agent-plugin`, beta) Faz 0'da denenecek; yetersiz kalırsa MCP for Unity (CoplayDev) kullanılacak. claude-mem, ECC ve graphify kullanılmıyor.
- **Neden:** VS Code'un tanılama bilgisiyle derleme hataları Unity'yi açmadan görülebilir. Unity eklentisi testleri ve build'leri editör üzerinden çalıştırabiliyor. Reddedilen eklentiler, kurulu olanlarla (superpowers, ponytail, context-mode) örtüşüyor ya da bu boyutta bir projede gereksiz.
- **Alternatifler:** Yalnızca batch modda Unity komutları (yavaş, ama her zaman çalışır).

## K-10: Çalışma düzeni (2026-12-06)

- **Karar:**
  - İş fazlara bölünür. Her fazın ayrı bir plan dosyası olur ve ancak önceki faz bitince yazılır.
  - Her adımdan sonra kısa bir rapor verilir ve onay beklenir.
  - İlerleme bir devir notunda tutulur. Yeni oturuma faz sonunda ya da konuşma uzadığında geçilir.
  - Depoyu değiştiren git komutlarını (add, commit, push ...) kullanıcı çalıştırır; Claude komutları ve Conventional Commits biçiminde mesaj önerir.
- **Neden:** Adımlar sindirilebilir kalır. D1–D3'ün sonuçları sonraki tasarımı değiştirebileceği için önceden ayrıntılı yazılan plan boşa gider. Bağlam penceresi kontrol altında tutulur.
- **Bulgu:** Claude Code'un status line'ı VS Code eklentisinde görünmüyor. Bağlam doluluğu `/context` komutuyla ya da faz sınırlarıyla takip ediliyor.

## K-11: Unity projesi ayarları ve JSON kütüphanesi (2026-12-06)

- **Karar:** `com.unity.nuget.newtonsoft-json` 3.2.2 kuruldu (kullanıcı onayıyla); `Evo.Core` onu precompiled referans olarak kullanır. `m_EnableEnhancedDeterminism: 1`. Fixed Timestep tam 0.02 s (`m_Count: 2822400`; Unity'nin varsayılanı 2822399, yani 0.02'den biraz küçük).
- **Neden:** Config/IO için JsonUtility `noEngineReferences` olan Core'da kullanılamaz. Belirlenimcilik deneyleri için fizik ayarları en baştan sabitlenir.
- **Alternatifler:** System.Text.Json (Unity'de resmî destek yok), JSON'u sonraya bırakmak.

## K-12: Unity'nin resmî Claude eklentisi ertelendi (2026-12-06)

- **Karar:** `unity@unity-agent-plugin` Faz 0'da kurulmadı. Sim fazında (ArticulationBody yaratıkları) yeniden değerlendirilecek. O zamana kadar testler batch komutuyla çalışır.
- **Neden:** Batch komutu yeterli ve deneylerin çalışma biçimiyle aynı. Eklentinin CLI'ı açık editör istiyor, batch koşuları ise editörün kapalı olmasını gerektiriyor. Eklenti her oturuma (Unity dışı projeler dahil) bir SessionStart talimatı ekliyor. Ayrıca Unity CLI ve adı/sürümü belgelenmemiş bir Pipeline paketi gerektiriyor.
- **Alternatifler:** Şimdi kurup denemek; MCP for Unity (CoplayDev). K-09'daki "Faz 0'da denenecek" kısmının yerini alır.

## K-13: Plan ve proje belgeleri depoya alınmaz (2026-12-06)

- **Karar:** `docs/superpowers/` ve `bitirme-dokumanlar/` `.gitignore`'da kalır. Başka makinede çalışırken bu klasörler elle taşınır.
- **Neden:** Kullanıcının tercihi.
- **Alternatifler:** İkisini ya da yalnızca `docs/superpowers/`'ı gizli depoya almak.

## K-14: Genom SDD'deki gibi parça ağacıdır (2026-12-12)

- **Karar:** `Genome` bir `PartGene` listesi ve bir `ControllerGene` tutar; GA için genleri sabit sırayla düz dizi olarak verir. Genom dosyası SDD Ek A'daki `parts` biçiminde yazılır; tasarım belgesindeki `body[]`/`ctrl[]` alanlarının yerini alır. Açılar radyandır.
- **Neden:** SDD TK-06 (kesin karar) ağaç yapısını istiyor; prototip SDD'nin ayrıntılı tasarımını da sınamalı.
- **Alternatifler:** İki düz `float` dizisi (daha az kod, ama SDD'den sapar).

## K-15: Proje haritası: nedeni elle, yapısı betikle (2026-12-12)

- **Karar:** `docs/harita.md` katmanları, veri akışını, genom modelini, deney izleme tablosunu ve sözlüğü elle anlatır. `tools/harita.py` (yalnız standart kütüphane) asmdef ve `.cs` dosyalarından otomatik bölümü ve `docs/harita.html` sayfasını üretir; `--check` otomatik bölüm eskiyse hata verir.
- **Neden:** Proje büyümeden görsel ve analitik bir bakış gerekiyor; anlık çizimler eskir, koddan üretilen bölüm eskidiğini söyler.
- **Alternatifler:** Yalnızca graphify (kalıcı değil, neden bilgisini tutmaz), Doxygen (yeni bağımlılık), yalnızca elle diyagram.

## K-16: Sinir ağı çıkışı ve saat girdileri (2026-12-17)

- **Karar:** Ağın [−1; 1] çıkışı eklemin açı sınırıyla çarpılır (hedef = `limit · çıkış`). Saat girdileri sin/cos(2π·`freq`·t) kontrolcünün içinde üretilir; fizik katmanı yalnızca 18 algılayıcı değeri verir.
- **Neden:** Belge ölçeklemeyi söylemiyor; bu, sinüs kontrolcüsüyle aynı hedef aralığını verir. `freq` genomda olduğu için saati fizik katmanının bilmesi gerekmez.
- **Alternatifler:** Çıkışı sabit bir açıyla çarpmak; 20 girdinin tamamını fizik katmanında doldurmak.

## K-17: `phase` geni sarılır, diğerleri kırpılır (2026-12-17)

- **Karar:** Mutasyon `phase` genini sınırın dışına taşırsa değer aralığın öbür ucundan devam eder; diğer genler sınıra kırpılır. `GeneRange.Wraps` bunu işaretler.
- **Neden:** Faz döngüseldir; kırpma değerleri 0 ve 2π'de yığar.
- **Alternatifler:** Bütün genleri kırpmak.

## K-18: Commit'leri Claude atabilir (2026-12-25)

- **Karar:** Claude, kontrolü geçen her adımdan sonra `git add` ve `git commit` çalıştırabilir. Mesaj yalnızca Conventional Commits başlığıdır; gövde ve imza satırı yazılmaz. Push dahil depoyu değiştiren diğer komutlar kullanıcıda kalır. K-10'daki git maddesinin yerini alır.
- **Neden:** Kullanıcının tercihi; işin daha hızlı ilerlemesi.
- **Alternatifler:** Commit'leri de kullanıcının çalıştırması (K-10).

## K-19: Modellere göre iş bölümü ve faz sonu denetimi (2026-12-25)

- **Karar:**
  - Tasarımı ve kontrolü ana oturum (Opus 5.6), kodlamayı `coder` ajanı (Sonnet 5.6) yapar. Ana oturum diff'i kendisi okur ve testleri kendisi yeniden koşar.
  - Her fazın sonunda `phase-auditor` ajanı (Opus 5.6, sıfır bağlam) kodu görmeden, yalnızca belgeden kendi testlerini yazar ve koşar; kodu ancak sonra okur. Kod hataları düzeltilmeden faz kapanmaz.
  - Adım başına onay kalkar, rapor faz sonunda verilir. Yeni paket, kapsamı ya da SRS/SDD'yi etkileyen karar ve iki denemede çözülemeyen test için durulur. K-10'daki onay maddesinin yerini alır.
- **Neden:** Kullanıcının tercihi. Kodu yazanın testleri kendi yanılgısını tekrarlayabilir; belgeden bağımsız yazılan testler bunu yakalar.
- **Alternatifler:** Denetçiyi her adımda çalıştırmak (yavaş; takvim dar). Her şeyi tek oturumda yapmak (bağımsız göz olmaz).

## K-20: Prototipin kapsamı daraltıldı (2026-12-25)

- **Karar:** Kesin yapılacaklar D1, D2, D3 ve D5'in sinüs kısmı. Zaman kalırsa D4, sonra D5'in sinir ağı kısmı. D6 (RL) bahar dönemine bırakıldı (K-07'deki C yolu).
- **Neden:** 25 Aralık itibarıyla fizik katmanı ve deneyler başlamadı; rapor 27 Aralık'ta, sunum 3 Ocak'ta. D1–D3 olmadan evrim sonuçlarına güvenilmez; yürüyen yaratık sunumun ana çıktısıdır.
- **Alternatifler:** Altı deneyi de denemek (hepsinin yarım kalma riski yüksek).

## K-21: Öğretme dosyalarını faz sonunda ayrı ajan yazar (2026-12-25)

- **Karar:** Her commit'in öğretme dosyasını, faz denetimi bitip düzeltmeler commit edildikten sonra `teacher` ajanı (Sonnet 5.6) yazar. Ana oturum dosyaları koda karşı kontrol eder; soru-cevabı da ana oturum yapar.
- **Neden:** Kodlama sırasında akış bölünmez ve dosyalar denetimden geçmiş kodu anlatır. Alt ajan kullanıcıyla konuşamadığı için soru-cevap ona verilemez.
- **Alternatifler:** Her commit'ten hemen sonra yazmak (denetimde değişen kod için dosya eskir). Ana oturumun yazması (kodlamayı yavaşlatır).

## K-22: GA ve kontrolcü sınıfları SDD'den farklı adlandırıldı (2026-12-25)

- **Karar:** SDD'deki `EvolutionEngine`, `TournamentSelection`, `UniformCrossover`, `GaussianMutation` ve `NNController` yerine `GeneticAlgorithm`, `Operators` (üç işlem tek statik sınıfta) ve `NeuralController` kullanılıyor. Kontrolcüler `Evo.Sim` yerine `Evo.Core`'da.
- **Neden:** Üç işlem durum tutmayan birer kısa fonksiyon; ayrı sınıflar gerekmiyor. Kontrolcü matematiği Core'da olunca fizik çalıştırmadan EditMode'da sınanıyor (K-01). Faz 2 denetimi, farkın yazılı olmadığını buldu.
- **Alternatifler:** SDD adlarını kullanmak (her işlem için bir sınıf).
- **SDD'ye etkisi:** Prototip temel alınırsa sınıf listesi güncellenmeli.

## K-23: Erken durdurulan birey kalan süreyi son hâliyle geçirmiş sayılır (2026-12-25)

- **Karar:** Birey 5. saniyede durdurulursa, o anda devrikse kalan 10 saniye `t_devrik`'e, havadaysa `t_havada`'ya eklenir. İlerleme (Δx) durdurulduğu andaki değerdir. Benzetim yine 5. saniyede biter.
- **Neden:** SDD puanı "o ana kadarki ölçümlerle" hesaplıyor; ceza 5. saniyede kesildiği için devrilip kıpırdamayan birey (−1,5), devrilip 0,2 m ilerleyenden (−6,3) iyi puan alıyordu. Yeni kuralla ilki −6,5 alır.
- **Alternatifler:** SDD'deki kural (ilerlemeyi cezalandırır). Erken durdurmayı kapatmak (sıralama doğru olur, ama hesaplama süresi artar).
- **SRS/SDD'ye etkisi:** FR-FT-05 ve SDD 5.4 revize edilmeli (`revizyon-onerileri.md`).

## K-24: Öğretme dosyaları faz klasörlerinde durur (2026-12-25)

- **Karar:** `sessions/teaching/faz-NN/` altında fazı baştan sona anlatan bir `00-genel.md` ve ondan bağlantı verilen, okuma sırasıyla numaralı commit dosyaları (`01-<konu>.md` ...) bulunur. İkisini de faz sonunda `teacher` yazar (K-21).
- **Neden:** Kullanıcının tercihi. Tek klasörde büyük resim görünmüyordu ve okuma sırası belli değildi.
- **Alternatifler:** Tarihe göre adlandırılmış tek klasör (önceki düzen).

## K-25: Yapılandırma ve genom dosyaları katı okunur (2026-12-25)

- **Karar:** Bilinmeyen, yinelenen ya da yanlış türde alan hatadır; bütün hatalar alan yollarıyla tek mesajda listelenir. Sinüs kontrolcüsünde `nn_hidden` verilmesi de hatadır. Genom dosyasında bunlara ek olarak eksik alan ve şablondan farklı yapı reddedilir. Genom dosyasının alan adları: `joint {axis, min, max}`, `sine {amplitude, phase, offset}`; `face` ve `axis` koddaki enum adlarıdır.
- **Denetimden sonra eklenen kurallar:** `010` gibi JSON'da olmayan sayı biçimleri reddedilir (Json.NET 8 okuyor). Isınmanın bittiği adım, erken durdurma adımıyla ya da son adımla aynı olamaz; aynı olursa hiçbir şey ölçülmez. `(w_fallen + w_airborne) · duration` 1.000.000'dan küçük olmalıdır; yoksa geçerli bir birey geçersiz bireyden düşük puan alabilir.
- **Neden:** Yazım yanlışı sessizce varsayılan değere dönerse saatler süren bir deney yanlış ayarla koşar ve sonuçtan anlaşılmaz.
- **Alternatifler:** Bilinmeyen alanı uyarıyla geçmek (toplu koşuda uyarıyı kimse görmez). Json.NET'in sınıfa doğrudan çevirmesi (`"10"` ve `10.0` tam sayı sayılır, ilk hatada durur).
- **SRS/SDD'ye etkisi:** Alan adları tasarım belgesinden alındı, SDD Ek A'daki örnekle tek tek karşılaştırılmadı.

## K-26: Başlatılan faz, planı dahil onay beklemeden biter (2026-12-25)

- **Karar:** Kullanıcı fazı başlatınca plan, adımlar, denetim, denetim düzeltmeleri ve öğretme dosyaları ara onay olmadan yapılır; tek rapor en sonda verilir. Denetim düzeltmelerini mimar (ana oturum) tasarlar, `coder` yazar. K-19'daki durma koşulları geçerlidir. Faz `devir` becerisiyle kapanır; sonraki faz yeni oturumda başlar.
- **Neden:** Kullanıcının tercihi. K-19 adım onayını kaldırmıştı, ama faz planının onay bekleyip beklemediği ve düzeltmeleri kimin yazdığı açık değildi. Yeni oturum temiz bağlamla başlar; gereken her şey dosyalardadır.
- **Alternatifler:** Faz planını kodlamadan önce kullanıcıya onaylatmak. Fazları aynı oturumda sürdürmek (konuşma uzadıkça özetlenir, ayrıntı kaybolur).

## K-27: Yaratığın parçaları yalnızca zeminle çarpışır (2026-12-25)

- **Karar:** Bütün yaratık parçaları tek bir fizik katmanındadır (8) ve her gövde bu katmanı `excludeLayers` ile dışlar. Bir yaratığın parçaları birbiriyle, yaratıklar da birbiriyle çarpışmaz.
- **Neden:** Bağlantı noktaları bağımsız çekildiği için rastgele genomda bacaklar iç içe başlayabilir. Çarpışma açık olsaydı motor onları ilk adımda sertçe iterdi; bu hem D1'i bozar hem de evrimin yararlanacağı bir açık olur. K-03'teki 32 katman sınırı burada sorun değil, çünkü bütün yaratıklar aynı katmanı paylaşır.
- **Bedeli:** Bacaklar birbirinin ve gövdenin içinden geçebilir; videoda görünebilir.
- **Alternatifler:** İç içe başlayan genomu geçersiz saymak (rastgele popülasyonun büyük bölümü elenebilir). Çarpışmayı açık bırakmak.
- **SRS/SDD'ye etkisi:** SDD TK-05'teki katmanla ayırma, yaratık başına bir katman yerine tek ortak katmanla yapılabilir.

## K-28: "Havada" hiçbir parçanın zemine değmemesidir (2026-12-25)

- **Karar:** `t_havada`, dokuz parçanın hiçbirinin en alçak noktası zemine 0,02 m'den yakın değilken artar.
- **Neden:** Tasarım belgesi bunu tanımlamıyor. Yalnızca ayaklara bakılsaydı sırtüstü düşen yaratık hem devrik hem havada sayılır, iki kez cezalanırdı.
- **Alternatifler:** Hiçbir ayağın zemine değmemesi.
- **SRS/SDD'ye etkisi:** SDD'nin kendi tanımı kontrol edilmedi; farklıysa ya da yoksa belgeye bu tanım yazılmalı.

## K-29: Her adımı yeni bir `coder` yazar (2026-12-25)

- **Karar:** Her adım yeni bir `coder` ajanıyla başlar; o adımın düzeltmeleri aynı ajana geri gönderilir. Denetim düzeltmelerinin tümünü tek bir yeni `coder` yazar; adımlara bölünürlerse her adım yine yeni ajanla başlar.
- **Neden:** Adımın tasarımı faz dosyasındadır. Yeni ajan plandaki eksiği görünür kılar, önceki adımların çıktısını ve varsayımlarını taşımaz. Düzeltmede ise kodu yazan ajan bağlamı zaten bilir.
- **Alternatifler:** Faz boyunca tek `coder` (bağlam uzar, eksik plan fark edilmez). Her düzeltmede yeni ajan (aynı dosyalar baştan okunur).

## K-30: Büyük faz, koddan önce alt fazlara bölünür (2026-12-25)

- **Karar:** Mimar, faz planını yazarken plan 5 adımı geçiyorsa ya da fazda hem yeni kod hem uzun deney varsa fazı alt fazlara (6a, 6b) böler. Her alt fazın kendi plan dosyası, denetimi ve devri olur. Bölme kullanıcıya tek satırla bildirilir, onay beklenmez; içerik değişirse sorulur. Faz ortasında konuşma otomatik özetlenirse o adım bitirilir, `devir` yapılır ve faz yeni oturumda sürer.
- **Ön tahmin** (kesin karar plan yazılırken verilir):

  | Faz | Bölme |
  |---|---|
  | 5 | Tek oturum |
  | 6 | 6a: yürütücü ve headless build. 6b: D1–D3 koşuları ve bulgular |
  | 7 | Tek oturum |
  | 8 | 8a: D5 sinüs. Zaman kalırsa 8b: D4, sonra 8c: D5 sinir ağı |
  | 10 | Tek oturum |

- **Neden:** Dört adımlık Faz 3 oturumunun bağlamı en çok 264 bin token'a çıktı; otomatik özetleme sınırı 400 bin. Deneyler denetimden geçmiş kodla koşmalıdır, yoksa bulunan bir hata sonuçları geçersiz kılar.
- **Alternatifler:** Tek fazı birden çok oturuma yaymak (yarım faz devredilir, denetim en sona kalır). Özetleme sınırını 1 milyona çıkarmak (her çağrı daha uzun bağlamı yeniden okur).

## K-31: Çözücü yineleme sayısı D1'de ölçülerek seçilir (2026-12-25)

- **Karar:** D1'e bir tarama eklenir: referans yaratık ve rastgele genomlar 6, 12, 30 ve 60 çözücü yinelemesiyle çalıştırılır. Yineleme sayısı bu sonuca göre D2, D3 ve D5'ten önce seçilir. Referans yaratığın yürüyüşü tasarım belgesinin Ek A'sındaki gibi kalır.
- **Neden:** Kullandığımız 6, Unity'nin varsayılanıdır; bilerek seçilmedi. Ön denemede referans yaratık 6'da ayakta kaldı, 12, 30 ve 60'ta devrildi (tek yaratık, birer koşu; `bulgular.md` D1). Fizik yeterince doğru çözülmüyorsa evrim gerçek bir yürüyüş yerine çözücü hatasından yararlanan bir hareket bulabilir. Sayı sonradan değişirse D2'nin süreleri ve D5'in sonuçları geçersiz kalabilir.
- **Referans neden değişmiyor:** Görevi D1–D3'te sabit bir ölçü olmak. Yürüyüşü ön-arka simetrik olduğu için bir ileri yönü yok, ama bu deneyler için yürümesi gerekmiyor.
- **Alternatifler:** 6'da kalmak (sonuçların ayara bağlı olduğu bilinerek). Taramasız yüksek bir sayı seçmek (hesap süresi boşa artabilir). Referansa diz sapması verip yürütmek (sunum için sonra yapılabilir; −0,2 ile 1,52 m gitti).

## K-32: Değerlendirici kendi yerel fizik sahnelerini kullanır (2026-12-25)

- **Karar:** `Evaluator` iki yerleşimde de yaratıkları kendi açtığı yerel fizik sahnelerinde benzetir: şeritte bir sahne, ayrı sahnelerde yaratık başına bir sahne. Sahneler bir kez açılır ve her grupta yeniden kullanılır. Zeminin merkezi her zaman z = 0'dadır. Ölçümü biten yaratık hemen yok edilir.
- **Neden:** Aynı kod iki yerleşimi de sürer ve açık sahnedeki nesneler benzetime karışmaz. Sahne kapatma kare sonunda tamamlandığı için grup başına yeni sahne açmak onları biriktirirdi. Zemin grubun ortasına göre kurulunca aynı şeridin sonucu grup büyüklüğüyle değişti; sabit merkezde değişmedi. Biteni yok etmek kalanların sonucunu değiştirmedi (ön ölçüm).
- **Bedeli:** Unity çalışırken sahne açmaya yalnızca play modunda ve build'de izin veriyor. Tasarım belgesindeki `-executeMethod` yolu edit modunda değerlendirici kuramaz; Faz 6a'da çözülecek.
- **Alternatifler:** Şeritleri varsayılan sahnede benzetmek (edit modunda da çalışır, ama iki ayrı yol gerekir ve ayrı sahneler yine play modu ister). Her grup için sahneleri kapatıp yeniden açmak.
- **Açık:** Hangi yerleşimin kullanılacağını D2 ve D3 belirleyecek (K-03).
- **Güncelleme (2026-12-25):** Yerleşim K-33 ile seçildi.

## K-33: Evrimde bütün yaratıklar aynı noktadan başlar (2026-12-25)

- **Karar:** Evrim deneylerinde tek sahne ve şerit aralığı 0 kullanılır (`placement: lanes`, `lane_spacing: 0`). 20 m aralıklı şeritler iki iş için kalır: D3'te konumun puanı değiştirdiğini göstermek ve D5'in en iyi yaratığını 100 şeritte koşarak yürüyüşünün ne kadar dayanıklı olduğunu ölçmek. K-03'teki yerleşim seçiminin yerini alır.
- **Neden:** Şeritte puan genomun düştüğü şeride bağlı: 100 rastgele genomun 97'si ayrı sahnedekinden farklı sonuç aldı, fitness farkı en çok 6,5. Aralık 0'da aynı genom hep aynı puanı alıyor. Sonuç ayrı sahnelerle bit düzeyinde aynı, süre yaklaşık üçte biri (100 birey 3,1 s; ayrı sahneler 10,3–10,8 s, şerit 1,8 s). Yaratıklar birbiriyle çarpışmadığı için iç içe durabilirler (K-27).
- **Bedeli:** Küçük farklara karşı hassasiyet yok olmuyor, yalnızca görünmüyor: evrim kırılgan bir yürüyüş seçebilir. 100 şeritlik dayanıklılık testi bunu ölçmek için var.
- **Alternatifler:** Şerit (puan şansa bağlı). Ayrı sahneler (aynı sonuç, daha yavaş). Her genomu herkese aynı olan birkaç farklı koşulda (eğim, sürtünme, küçük engel) deneyip puanların ortalamasını almak: dayanıklı yürüyüş için doğru yol, ama süreyi koşul sayısıyla çarpar; bahar dönemine öneri.
- **Yeniden bakılacak durum:** Sayılar ön ölçümden. D2 ve D3 üç yerleşimi de ölçer; beklenmedik bir sonuç çıkarsa karar yeniden ele alınır.
- **SRS/SDD'ye etkisi:** SDD TK-05 ve 7. bölüm, SRS NFR-01: "aynı genom konumdan bağımsız aynı puanı alır" varsayımı şerit yerleşiminde ön ölçüme göre tutmuyor. D3'ten sonra `revizyon-onerileri.md`'ye yazılır.


## K-34: D1–D3 ayrı mod değil, birer deney dosyasıdır (2026-12-25)

- **Karar:** Yürütücünün tek işi vardır: bir yapılandırmayı nesil nesil koşmak. Tasarım belgesindeki `stability`, `timing` ve `repro` modları yazılmaz; D1, D2 ve D3 tek nesillik deneyler olarak aynı yoldan koşar. Bunun için yapılandırmaya iki alan eklenir: `sim.solver_iterations` (K-31'deki tarama) ve `start_from_reference` (0. nesil referans yaratığın kopyaları). Koşuların listesi `tools/deney.py`'dedir.
- **Neden:** Üç modun istediği her sayı zaten `individuals.csv` ve `generations.csv`'de var. Ölçülen kod, D5'te evrimi koşan kodun aynısı olur; ayrı bir ölçüm yolu ayrıca sınanmak zorunda kalırdı. Her koşunun ayarı kendi klasöründeki `config.json`'da durur.
- **Bedeli:** D2'nin 45 koşusu 45 ayrı süreçtir; her biri birkaç saniyelik açılış süresi ekler (ölçülen süreye girmez).
- **Alternatifler:** Tasarım belgesindeki üç mod (daha çok kod ve kendi çıktı biçimleri).

## K-35: Ekransız çalıştırma build ile yapılır (2026-12-25)

- **Karar:** Deneyler `CreatureEvo.exe -batchmode -nographics -config <dosya> -out <klasör>` ile koşar. Build, Unity'nin `-buildWindows64Player` seçeneğiyle alınır. Tasarım belgesindeki `-executeMethod Runner.Cli.Run` yolu ve "Run experiment" editör menüsü yazılmaz.
- **Neden:** Değerlendirici edit modunda çalışamıyor (K-32); `-executeMethod` tam orada çalışır. Build'in ön denemede verdiği sonuç editörle bit düzeyinde aynı ve biraz daha hızlı (100 birey 2,5 s; editör 2,9 s). Koşu sürerken editör açık kalabilir.
- **Bedeli:** Kod değişince build yenilenmelidir; `tools/deney.py` bunu her çalıştırmada kendisi yapar.
- **Alternatifler:** `-executeMethod` ile play moduna geçip koşmak (geçişte kod yeniden yüklenir, durumu dosyada taşımak gerekir).

## K-36: Çözücü yineleme sayısı 255 (2026-12-25)

- **Karar:** D2, D3 ve D5 255 çözücü yinelemesiyle koşar; `solver_iterations` varsayılanı 6 yerine 255 olur. Çözücü türü (PGS) ve fizik adımı (0,02 s) değişmez. D5'in en iyi yaratığı N = 60'ta da denenir ve sonuç `bulgular.md`'ye yazılır. Kararı kullanıcı verdi.
- **Neden:** K-31'deki seçim için D1'den önce konan ölçütü 6, 12, 30 ve 60'ın hiçbiri sağlamadı. Ölçüt: fitness sırasının 255 ile uyumu (Spearman ρ) en az 0,90 ya da aynı genomların yalnızca konumu değişince kalan uyumun en çok 0,02 altında. 60'ta ρ 0,66–0,69, konum tabanı 0,87. Devrilip yatan yaratıklar çıkarılınca 0,73–0,88'e karşı 0,92–0,94: sonuç aynı, fark daha küçük. (Ölçüt faz planındadır; o klasör git'te izlenmediği için tarihini git gösteremez.) 255 Unity'nin kabul ettiği en yüksek değer; 100 yaratık 9,4 s sürüyor ve 60 s sınırının altında kalıyor.
- **Bedeli:** Değerlendirme 60'a göre 2,4, 6'ya göre 3 kat yavaş; PlayMode testleri 48 s yerine 159 s sürüyor. 255'in yakınsadığı da kanıtlanmadı: 0,01 s adımla sıralama yine değişiyor (ρ = 0,59).
- **Alternatifler:** N = 60 (hızlı, çözücü hatasından yararlanan yürüyüş riski daha yüksek). N = 6 (en hızlı, uyum 0,30–0,32). TGS çözücü (yineleme arttıkça kararsızlaşıyor: 255'te 60 / 1000). 0,01 s adım (süre iki kat, belgelerdeki 0,02 s değişir, daha doğru olduğunu gösteren ölçüm yok).
- **Testlere etkisi:** Faz 5 denetiminin senaryoları 6 yinelemedeki hareketlere göre seçilmişti; ortak ayarları açıkça 6 yazar, beklentileri değişmedi.
- **SRS/SDD'ye etkisi:** SDD fizik ayarlarına çözücü türü ve yineleme sayısı eklenmeli.

## K-37: Oynatma, değerlendiricinin kendisiyle ve ekransız yapılır (2026-12-25)

- **Karar:** Kaydedilmiş genom `CreatureEvo.exe -batchmode -replay <genom> -config <dosya> -frames <klasör>` ile oynatılır. `Evaluator` her fizik adımından sonra bir geri çağırma yapar, kareler oradan PNG olarak yazılır. Oynatmanın fitness'ı dosyadaki değerle birebir aynı değilse komut hata verir. Canlı bir oynatma penceresi ve tasarım belgesindeki ayrı `Replay/` klasörü yapılmaz; kod `Evo.Runner`'dadır.
- **Neden:** Ayrı bir oynatma döngüsü, ölçülen hareketten farklı bir hareket gösterebilirdi (zemin, başlangıç noktası, yineleme sayısı, sürüş sırası). Aynı kodla ve fitness denetimiyle videodaki hareketin puanı alan hareket olduğu bilinir. Kareler gerçek zamana bağlı değildir, yani takılma olmaz.
- **Bedeli:** Yaratığa başka açıdan bakmak için kod değişir ve video yeniden üretilir. Yalnızca 0. sıradaki konum oynatılır; 20 m aralıklı şeritte başka bir şeritte ölçülmüş yaratık denetimden geçmez.
- **Alternatifler:** Canlı pencere ve ekran kaydı (her video elle çekilir). Unity Recorder paketi (yeni paket, yalnızca editörde çalışır).

## K-38: Grafik için matplotlib, video için OpenCV (2026-12-25)

- **Karar:** `tools/grafik.py` matplotlib 3.10.8, `tools/video.py` opencv-python 4.13.0.92 kullanır; sürümler `tools/requirements.txt`'te. `deney.py`, `ozet.py` ve `harita.py` standart kütüphanede kalır. Kararı kullanıcı verdi.
- **Neden:** İkisi de makinedeki Python 3.14'te kuruluydu. OpenCV, Windows'un kendi kodlayıcısıyla (Media Foundation) H.264 mp4 yazabiliyor; ffmpeg gerekmiyor.
- **Bedeli:** Video yazımı Windows'a bağlı. 15 saniyelik video yaklaşık 35 MB (deneme videosundan hesap); `experiments/videos/` git'e girmez.
- **Alternatifler:** Kütüphanesiz SVG (eksen ve açıklama kodu bize kalır). ffmpeg (dosya küçülür, ayrıca kurulması gerekir).

## K-39: Yürüme puanı D5'ten önce kısa bir denemeyle seçilir (2026-12-25)

- **Karar:** D5'ten önce iki ölçü eklenir: gövdenin yere değdiği süre ve yere değen parçaların kayma mesafesi. Dört puan 10 nesil × 3 tohumla denenir: bugünkü (SDD Eş. 5.4), gövde teması cezalı, kayma cezalı, ikisi birden. Neyin "yürüme" sayılacağının ölçütü ve ceza ağırlıkları koşudan önce yazılır. Ölçütü sağlayan en sade puan D5'te kullanılır; hiçbiri sağlamazsa kullanıcıya sorulur. Kararı kullanıcı verdi.
- **Neden:** D3'ün en iyi üç yaratığı H5'in 5 m'sini geçiyor ama yürümüyor: ikisi bir ayağını, biri gövdesini sürekli yerde kaydırıyor (`bulgular.md` D5). Bugünkü puan bunu yürümeden ayıramıyor. Hangi cezanın yeteceği ölçülmedi; fazla büyük bir kayma cezası yaratığa yerinde durmayı öğretebilir.
- **Bedeli:** Yaklaşık 13 dakika koşu (12 koşu; D3'te 10 nesil 66 s sürdü) ve yeni ölçülerin kodu, testleri ve denetimi. D1–D3 bugünkü puanla ölçüldü; onların sonuçları değişmez, ama fitness değerleri D5'inkilerle karşılaştırılamaz.
- **Alternatifler:** İki cezayı denemeden eklemek (ağırlık ölçülmeden seçilir). Yalnızca gövde temasını devrilme saymak (1. ve 3. tohumun ayak kaydırmasını engellemez). Puanı değiştirmeyip temas ve kaymayı raporlamak.
- **SRS/SDD'ye etkisi:** SDD Eş. 5.4, SRS FR-FT-01 ve Plan H5; seçilen puanla birlikte `revizyon-onerileri.md`'ye yazılır.
- **Güncelleme (2026-12-26):** Deneme koşuldu, dört puanın hiçbiri ölçütü (K-41) sağlamadı: yürüyen en iyi sayısı bugünkü 2, gövde 1, kayma 0, ikisi 0 (3 tohumda). Karardaki kurala göre seçim kullanıcıya soruldu.

## K-40: Süreç aşama aşama kaydedilir (2026-12-26)

- **Karar:** Yaratıkların zaman içinde ne yaptığı `docs/surec.md`'de tutulur: devrilme, sürünme, kayma ve yürüme aşamaları, nesillere göre, resim ve sayıyla. Kötü sonuçlar da yazılır, sonradan silinmez. Her evrim deneyinden sonra bir bölüm eklenir. İsteyen kullanıcı.
- **Neden:** Son nesle bakmak evrimin nasıl ilerlediğini göstermiyor. "İlerliyor ama yürümüyor" gibi ara durumlar puanın neden değiştiğini anlatıyor; rapor ve sunum bunu ister. `bulgular.md` varsayımlara göre düzenli, zamana göre değil.
- **Bedeli:** Her deneyden sonra en iyinin değiştiği nesillerin videosu üretilir (video başına yaklaşık 17 s, 36 MB; git'e girmez) ve resimler depoya girer (tohum başına yaklaşık 0,3 MB).
- **Alternatifler:** Yalnızca son neslin videosu (ara durumlar kaybolur). Bütün nesillerin videosu (en iyi çoğu nesilde aynı kaldığı için tekrar).

## K-41: Kayma 5 mm eşiğiyle ölçülür, "yürüme" dört koşulla tanımlanır (2026-12-26)

- **Karar:** Yeni ölçülerde bir parça, en alçak noktası 5 mm'nin altındaysa yerdedir. Kayma, yerdeki parçaların en alçak noktalarının yatay yolunun toplamıdır; ayak adımı, en az 1 cm kalkıp başka bir ayak yerdeyken yeniden basmaktır. "Yürüyor": Δx ≥ 1 m; devrik ve gövdesi yerde geçen süreler en çok 0,13 s; en az iki ayak dörder adım; kayma < Δx. K-39'daki deneme bu ölçütle ve 0,5 ağırlıklarla yapılır; bir puan, üç tohumun üçünde de son neslin en iyisi yürüyorsa geçer. "Havada" ölçüsü ve ayak sensörü 2 cm'de kalır.
- **Neden:** Faz 7'nin 2 cm'lik eşiği alçak adım atan ayağı "yerde kayıyor" saymış. Ham kayıtta D3'ün 1. ve 3. tohumu iki bacak üstünde adım atıyor; yalnızca 2. tohum gövdesini sürüklüyor. 2 cm ile ölçülen kayma, elle tasarlanmış ve dört ayağıyla basan bir yürüyüşü (oran 1,70) 3. tohumdan (1,40) daha kötü gösteriyordu. 5 mm'de sürüklenen gövde 1,57, yürüyüşler 0,37–0,96. Kayma < Δx sınırı ölçüme değil geometriye dayanır: hep yerde sürüklenen bir nokta en az Δx kadar kayar.
- **K-39'a etkisi:** Kararın gerekçesindeki "üçü de yürümüyor" cümlesi yanlıştı; doğrusu "biri yürümüyor". Deneme yine yapılır, çünkü bugünkü puan gövdesini sürükleyene yürüyenle aynı puanı veriyor (5,77'ye karşı 5,68 ve 5,25).
- **Bedeli:** İki ayrı temas eşiği var. Ölçüt iki bacakla yürüyeni de kabul eder; dört ayağın kullanılmasını istemez.
- **Alternatifler:** 2 cm'de kalmak (yürüyeni kayandan ayırmıyor). Çarpışma kuvvetini fizik motorundan okumak (daha doğru, yerel sahnelerde olay toplama kodu gerekir). Kayma için daha sıkı bir sınır, örneğin 0,3 (denenen 2500 tasarlanmış yürüyüşten hiçbiri geçmiyor).
- **SRS/SDD'ye etkisi:** H5'in "yürüme" tanımı ve temas eşiği; seçilen puanla birlikte `revizyon-onerileri.md`'ye yazılır.

## K-42: İki cezalı puan 100 nesille yeniden denenir (2026-12-26)

- **Karar:** K-39 denemesinde hiçbir puan geçmediği için `gövde` (`w_torso` 0,5) ve `ikisi` (`w_torso` 0,5, `w_slip` 0,5) puanları 100 nesil × 3 tohumla koşulur. Ölçüt K-41'deki gibi kalır: üç tohumun üçünde de son neslin (99.) en iyisi yürümeli. İkisi de geçerse sade olan (`gövde`) seçilir; geçen puanın koşuları D5'in koşuları olur. Hiçbiri geçmezse yeniden kullanıcıya sorulur. Koşudan önce yazıldı; kararı kullanıcı verdi.
- **Neden:** 10 nesillik deneme "puan kötü" ile "nesil az"ı ayıramıyor. `ikisi`nde üç yaratık da ayakta ve ilerliyordu ama kayıyordu; `gövde`de bir tohum yürüyordu.
- **Bedeli:** Yaklaşık 1 saat koşu. Bugünkü puan 100 nesille denenmiyor, yani uzun koşuda onunla karşılaştırma yok. `gövde` ayak kaydırmayı cezalandırmıyor; uzun koşu kaydırmayı yürüyüşe çevirmek yerine geliştirebilir.
- **Alternatifler:** Yürüyen genomdan başlatmak (D5'in sorusu değişir). Puana adım ödülü eklemek (yeni formül, kod ve denetim; kullanıcı bunu ayrı bir oturumda ve ayrı bir branch'te planlamak istiyor). Bugünkü puanla D5'e geçmek (gövdesini sürükleyen yine kazanabilir).
- **SRS/SDD'ye etkisi:** Seçilen puanla birlikte `revizyon-onerileri.md` 7'ye yazılır.
- **Güncelleme (2026-12-26):** Deneme koşuldu, iki puan da geçmedi (yürüyen en iyi: `gövde` 1/3, `ikisi` 1/3). Puan seçilmedi. Sonraki yol adım tavanı (Faz 8a-1b): kullanıcının onayı o fazın plan dosyasında kayıtlı. Sayılar: `bulgular.md` D5.
