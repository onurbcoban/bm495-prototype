# Proje haritası

> **Bu proje ne yapıyor?** Bilgisayarda dört bacaklı basit yaratıklar kuruyoruz ve onlara yürümeyi öğretmeye çalışıyoruz. Kimse "bacağını şöyle oynat" demiyor. Bunun yerine çok sayıda rastgele yaratık deniyoruz, en iyi yapanları seçiyoruz, onlardan biraz farklı yenilerini üretiyoruz ve bunu defalarca tekrarlıyoruz. Buna evrimsel algoritma denir.
>
> **Bu sayfa nasıl okunur?** Soldaki notlar konuyu günlük dille anlatır, sağda diyagram ya da tablo durur. Sırayla okursan büyük resimden ayrıntıya inersin.

"Neyi, neden, nerede" sorularının tek sayfalık cevabı. Elle yazılan bölümler niyeti anlatır; en alttaki otomatik bölüm kodun şu anki halini gösterir. Düz çizgi: kod var. Kesikli çizgi: henüz yazılmadı (yanında fazı).

## 1. Katmanlar

> Kodu dört kutuya ayırdık, her kutunun tek bir işi var.
>
> - **Core** işin beyni: yaratığın tarifi ve evrim kuralları. Unity olmadan da çalışır.
> - **Sim** fizik dünyası: tarifi alıp yaratığı kurar ve hareket ettirir.
> - **Runner** deney sorumlusu: neyin kaç kez deneneceğine karar verir.
> - **EditorTools** yalnızca geliştirirken kullanılan yardımcılar.
>
> **Ok ne demek?** "Onu kullanır." Oklar hep tek yöne gider: Core kimseye bağlı değildir. Bu yüzden fizik tarafını değiştirsek de evrim kuralları bozulmaz.

Ok "şunu kullanır" demektir. Bağımlılık tek yönlüdür; asmdef referansları ters yönü derlemede engeller.

```mermaid
flowchart TD
    Runner["Evo.Runner<br/>deneyler, komut satırı, oynatma"] --> Sim["Evo.Sim<br/>ArticulationBody, elle fizik adımı"]
    Runner --> Core["Evo.Core<br/>genom, GA, kontrolcü matematiği, fitness<br/>UnityEngine yok"]
    Sim --> Core
    Editor["Evo.EditorTools<br/>yalnızca editör"] -.-> Runner
    Tests["EditMode testleri"] --> Core
    PlayTests["PlayMode testleri"] --> Sim
    PlayTests --> Runner
```

## 2. Veri akışı (bir nesil)

> Bir **nesil**, aynı anda denenen yaratık grubudur. Her nesilde şu döngü döner:
>
> 1. Tarifler (genom) hazırlanır.
> 2. Her tariften bir yaratık kurulur.
> 3. Yaratık 15 saniye hareket eder.
> 4. Ne kadar iyi yaptığına puan verilir (fitness).
> 5. İyiler seçilir, karıştırılır, biraz değiştirilir ve yeni nesil çıkar.
>
> Bu döngüyü **ExperimentRunner** döndürür. Deneyler editörde değil, ekransız bir programda (**build**) koşar; programa deney dosyasını komut satırı (**Cli**) verir.
>
> **Çizgiler:** düz olan yazıldı, kesikli olan henüz yazılmadı. "Faz" hangi aşamada yazılacağını söyler.

```mermaid
flowchart TD
    Suite["tools/deney.py:<br/>D1-D3 koşuları"] --> Cli["Cli: build'in komut satırı"]
    Cli --> Runner["ExperimentRunner:<br/>nesil döngüsü, süre ölçümü"]
    Runner --> Config["Deney JSON'u:<br/>ConfigLoader, ExperimentConfig"]
    Config --> GA
    Rng["Rng + Seeds"] --> GA
    GA["GeneticAlgorithm: seçim,<br/>çaprazlama, mutasyon"] --> Genome["Genome"]
    Genome --> Build["CreatureBuilder,<br/>Creature"]
    Genome --> Ctrl["Sinüs / sinir ağı kontrolcüsü"]
    Ctrl -->|"hedef açılar"| Build
    Build --> Eval["Evaluator: grup, sahne, zemin,<br/>elle fizik adımı"]
    Eval -->|"adım adım konum, açı, temas"| Fit["FitnessTracker,<br/>WalkingFitness"]
    Fit -->|"puan"| GA
    Fit -->|"puan"| Stats["GenerationStats, Diversity"]
    Fit --> Out["ResultWriter: generations.csv,<br/>individuals.csv, best/gen_NNNN.json"]
    Stats --> Out
    Genome -->|"GenomeFile"| Out
    Out --> Summary["tools/ozet.py:<br/>D1-D3 ve K-39 tabloları"]
    Out --> Plot["tools/grafik.py:<br/>D2, evrim ve aşama grafikleri,<br/>video kareleri"]
    Out -->|"best/ genomu"| Replay["Replay, FrameRecorder:<br/>aynı Evaluator, PNG kareleri"]
    Replay --> Video["tools/video.py: mp4"]
```

## 3. Genom modeli

> **Genom**, bir yaratığın yapım tarifidir; canlılardaki DNA'ya benzer.
>
> Tarifte iki şey var: **gövde** (parçalar ne kadar uzun ve kalın, bacaklar nereden bağlanıyor) ve **kontrolcü** (eklemler ne zaman, ne kadar oynayacak).
>
> İki tür kontrolcü deneyeceğiz. **Sinüs**, eklemleri sabit bir ritimle sallar. **Sinir ağı**, yaratığın durumuna bakıp karar verir.
>
> Her yaratık dört bacaklıdır; evrim yalnızca ölçüleri ve hareketi değiştirir.

Gövde bir parça ağacıdır (K-14): 1 gövde + 4 bacak x 2 parça = 9 parça, 8 eklem.

```mermaid
classDiagram
    Genome *-- "9" PartGene : Parts
    Genome *-- "1" ControllerGene : Controller
    ControllerGene --> ControllerKind
    PartGene --> Face : bağlandığı yüz
    PartGene --> Axis : eklem ekseni
    QuadrupedTemplate ..> Genome : boş genom kurar
    GenomeBounds ..> GeneRange : her gene bir aralık
    GenomeBounds ..> QuadrupedTemplate : aralık değerleri
```

Evrim yalnızca sayıları değiştirir; yapı (parent, yüz, eksen) sabittir. GA genleri düz dizi olarak görür:

| Grup | Gen sayısı | Okuma / yazma | Sınırlar |
|---|---|---|---|
| Gövde | 35 = 3 + 8 x 4 bacak | `GetBodyGenes` / `SetBodyGenes` | `GenomeBounds.Body` |
| Sinüs kontrolcüsü | 25 = frekans + 3 x 8 eklem | `GetControllerGenes` / `SetControllerGenes` | `GenomeBounds.Controller` |
| Sinir ağı (16 gizli) | 473 = frekans + 472 ağırlık | aynı | aynı |

## 4. İzleme: hangi kod hangi varsayımı sınıyor

> Proje belgelerinde "bu çalışır" diye varsaydığımız şeyler var. Her **deney** (D1-D6) bunlardan birini sınar.
>
> Tabloyu soldan sağa oku: ne soruyoruz, hangi belge maddesinden geliyor, cevaplamak için ne yazmamız gerekiyor ve ne durumdayız.
>
> Cevap "hayır" çıkarsa bu başarısızlık değildir; belgeyi düzeltmek için bir bulgudur.

Deney sonuçları [bulgular.md](bulgular.md) dosyasına yazılır.

| Deney | Soru | Belge maddesi | Gereken kod | Koşulduğu faz | Durum |
|---|---|---|---|---|---|
| D1 | Eklemli yaratık kararlı mı? | TK-01, FR-YF-06 | `CreatureBuilder`, `Creature.Unstable`, `SimSettings.SolverIterations` | 6b | bitti: 15.000 değerlendirmenin hiçbiri kararsız değil, ama sıralama çözücü yinelemesine bağlı; 255 seçildi (K-36) |
| D2 | 100 birey 1 dakikadan kısa sürüyor mu? | NFR-08, TK-05 | `Evaluator`, `Placement` (şerit ve ayrı sahne), `ExperimentRunner` (süre) | 6b | bitti: evet; aralık 0'da 10,3 s, ayrı sahnelerde 33,6 s |
| D3 | Aynı tohum aynı sonucu veriyor mu? | NFR-01, SDD 7 | `Rng`, `Seeds`, `Evaluator`, `ExperimentRunner` | 6b | bitti: evet, dosyalar bayt bayt aynı; konumdan bağımsızlık şeritte tutmuyor, aralık 0'da tutuyor |
| D4 | Ayakta duran yaratık evrimleşiyor mu? | H4 (K-05) | GA, ayakta durma fitness'ı | 8b | zaman kalırsa (K-20); GA testli |
| D5 | Yürüme evrimleşiyor mu; sinir ağı sinüsten iyi mi? | H5, FR-YF-09 | yürüme fitness'ı, iki kontrolcü | 8a-1, 8a-2, 8c | GA, kontrolcüler ve yürüme fitness'ı testli; sinüs kesin, sinir ağı zaman kalırsa (K-20) |
| D6 | RL, GA'dan iyi mi? | K-07 | ML-Agents ajanı | 9 | bahara ertelendi (K-20) |

Bütün deneylerin ortak temeli genomdur (`Genome`, `GenomeBounds`); testleri `GenomeTests`, `GenomeGenesTests` ve `GenomeFactoryTests`.

## 5. Sözlük

> Konuşurken kullandığımız kelimeler ve kodda karşılıkları. Bir terimi unutursan buraya dön.

| Terim | Anlamı | Kod |
|---|---|---|
| Genom | Bir yaratığın evrimleşen bütün sayıları | `Genome` |
| Parça geni | Bir gövde parçasının boyutu, bağlantısı, eklemi | `PartGene` |
| Kontrolcü geni | Eklemleri neyin süreceği: sinüs ya da sinir ağı | `ControllerGene`, `ControllerKind` |
| Şablon | Sabit dört bacaklı yapı ve gen aralıkları | `QuadrupedTemplate` |
| Genom üretimi | Tohumdan rastgele genom ya da elle ayarlanmış referans yaratık | `GenomeFactory` |
| Gen sınırı | Mutasyonun dışına çıkamayacağı [min, max] | `GeneRange`, `GenomeBounds` |
| Tohum | Bütün rastgeleliğin başlangıç değeri | `Rng` (SplitMix64) |
| Tohum türetme | Deney tohumu + akış numarasından yeni tohum | `Seeds.Derive` |
| Kontrolcü | Zamana (sinir ağında duyulara da) bakıp eklem hedef açılarını hesaplar | `IController`, `SineController`, `NeuralController`, `ControllerFactory` |
| Turnuva | Rastgele birkaç bireyden en iyisini seçmek | `Operators.Tournament` |
| Çaprazlama | Çocuğun her genini iki ebeveynden birinden almak | `Operators.Crossover` |
| Mutasyon | Genlere küçük rastgele değişiklik eklemek | `Operators.Mutate`, `MutationSettings` |
| Elitizm | En iyi bireyleri değiştirmeden sonraki nesle aktarmak | `GeneticAlgorithm`, `GaSettings.EliteCount` |
| Çeşitlilik | Popülasyondaki bireylerin birbirinden ne kadar farklı olduğu (0 = hepsi aynı) | `Diversity` |
| Nesil istatistiği | Bir neslin en iyi, ortalama, en kötü puanı ve geçersiz sayısı | `GenerationStats` |
| Fitness | Bir genoma verilen puan: ilerleme eksi devrilme ve havada kalma cezaları; isteğe bağlı gövde teması ve kayma cezası (K-39) | `WalkingFitness`, `FitnessSettings` |
| Ölçüm | Benzetim boyunca toplanan ilerleme, devrik, havada ve gövdesi yerde geçen süreler, kayma yolu, ayak adımları | `FitnessTracker`, `Measurement` |
| Yerde / kayma / ayak adımı | Yerde: en alçak nokta 5 mm'nin altında. Kayma: yerdeki parçaların yatay yolu. Adım: ayağın en az 1 cm kalkıp yeniden basması (K-41) | `QuadrupedTemplate`, `Creature`, `FitnessTracker` |
| Yürüyor | K-41'in dört koşulunu sağlayan birey | `tools/ozet.py` (`walks`) |
| Erken durdurma | 5. saniyede ilerlememiş bireyi durdurmak; kalan süreyi son hâliyle geçirmiş sayılır (K-23) | `FitnessTracker` |
| Deney yapılandırması | Bir deneyin bütün ayarları; hatalı dosya deney başlamadan reddedilir | `ExperimentConfig`, `ConfigLoader`, `SimSettings` |
| Genom dosyası | Bir genomun JSON hâli; yazılıp aynen geri okunur | `GenomeFile` |
| Koşu klasörü | Bir deneyin çıktıları; eski koşular ezilmez | `RunDirectory`, `ResultWriter` |
| Yaratık | Bir genomdan fizik motorunda kurulan 9 parçalı, 8 eklemli gövde; parçaları yalnızca zeminle çarpışır (K-27) | `CreatureBuilder`, `Creature` |
| Sürücü | Eklemi hedef açıya çeken yay ve sönümleyici | `Creature.Drive`, `SimSettings.Stiffness` |
| Algılayıcı | Kontrolcünün gördüğü 18 sayı: eklem açıları, ayak teması, gövdenin yönü | `Creature.ReadSensors` |
| Havada | Hiçbir parça zemine değmiyor (K-28) | `Creature.Airborne` |
| Kararsızlık | Fiziğin bozulması: konum sonlu değil ya da bir parça 50 m/s'den hızlı | `Creature.Unstable`, `SimSettings.MaxSpeed` |
| Değerlendirici | Genom listesini gruplar hâlinde fizikte çalıştırıp her birine bir ölçüm veren sınıf | `Evaluator` |
| Yerleşim | Bir gruptaki yaratıkların nereye kurulduğu: tek sahnede şeritler ya da her birine ayrı sahne (K-32). Varsayılan aralık 0: hepsi aynı noktadan başlar (K-33) | `Placement`, `SimSettings.LaneSpacing` |
| Yerel fizik sahnesi | Kendi fiziği olan, öbür sahnelerden etkilenmeyen Unity sahnesi; yalnızca elle ilerletilir | `Evaluator` |
| Değerlendirme | Genomu 15 s benzetip ölçmek | `Evaluator.Evaluate` |
| Yürütücü | Bir deneyi baştan sona koşan döngü: değerlendir, puanla, yaz, yeni nesil üret | `ExperimentRunner` |
| Çözücü yinelemesi | Fizik motorunun eklem ve temasları her adımda kaç kez düzelttiği; çoğu daha doğru ama yavaş; 255 kullanılıyor (K-31, K-36) | `SimSettings.SolverIterations` |
| Build | Projeden üretilen, editörsüz çalışan program (`Builds/CreatureEvo.exe`) | `Cli` |
| Ekransız çalıştırma | Programın pencere açmadan, komut satırından koşması (K-35) | `Cli` |
| Koşu kümesi | Bir deneyin (D1, D2, D3) bütün ayar ve tohum birleşimleri (K-34) | `tools/deney.py` |

Kaynaklar `unity/CreatureEvo/Assets/Scripts/` altındadır. Kararların gerekçesi: [kararlar.md](kararlar.md).

## 6. Koddan üretilen görünüm

> Yukarıdaki bölümler **niyeti** anlatır ve elle yazılır. Bu bölüm **gerçeği** gösterir: bir betik kodu tarayıp şu anda hangi parçaların var olduğunu çizer.
>
> "Henüz tip yok" yazan kutu, o bölümün kodunun henüz yazılmadığı anlamına gelir.

`tools/harita.py` bu iki işaretin arasını doldurur; elle düzenlemeyin.

<!-- auto:begin -->
```mermaid
flowchart LR
    subgraph n_Evo_Core["Evo.Core"]
        n_Evo_CoreEvo_Core["<b>Evo.Core</b><br/>CoreInfo<br/>Rng<br/>Seeds"]
        n_Evo_CoreEvo_Core_Config["<b>Evo.Core.Config</b><br/>ConfigLoader<br/>ExperimentConfig<br/>Placement<br/>SimSettings"]
        n_Evo_CoreEvo_Core_Controllers["<b>Evo.Core.Controllers</b><br/>ControllerFactory<br/>IController<br/>NeuralController<br/>SineController"]
        n_Evo_CoreEvo_Core_Fitness["<b>Evo.Core.Fitness</b><br/>FitnessSettings<br/>FitnessTracker<br/>Measurement<br/>WalkingFitness"]
        n_Evo_CoreEvo_Core_GA["<b>Evo.Core.GA</b><br/>Diversity<br/>GaSettings<br/>GenerationStats<br/>GeneticAlgorithm<br/>MutationSettings<br/>Operators"]
        n_Evo_CoreEvo_Core_Genomes["<b>Evo.Core.Genomes</b><br/>Axis<br/>ControllerGene<br/>ControllerKind<br/>Face<br/>GeneRange<br/>Genome<br/>GenomeBounds<br/>GenomeFactory<br/>PartGene<br/>QuadrupedTemplate"]
        n_Evo_CoreEvo_Core_IO["<b>Evo.Core.IO</b><br/>GenomeFile<br/>ResultWriter<br/>RunDirectory"]
    end
    subgraph n_Evo_EditorTools["Evo.EditorTools"]
        n_Evo_EditorTools_empty["henüz tip yok"]
    end
    subgraph n_Evo_Runner["Evo.Runner"]
        n_Evo_RunnerEvo_Runner["<b>Evo.Runner</b><br/>Cli<br/>ExperimentRunner<br/>Replay"]
    end
    subgraph n_Evo_Sim["Evo.Sim"]
        n_Evo_SimEvo_Sim["<b>Evo.Sim</b><br/>Creature<br/>CreatureBuilder<br/>Evaluator"]
    end
    n_Evo_EditorTools --> n_Evo_Core
    n_Evo_EditorTools --> n_Evo_Sim
    n_Evo_EditorTools --> n_Evo_Runner
    n_Evo_Runner --> n_Evo_Core
    n_Evo_Runner --> n_Evo_Sim
    n_Evo_Sim --> n_Evo_Core
```

| Assembly | Public tip |
|---|---|
| Evo.Core | 34 |
| Evo.EditorTools | 0 |
| Evo.Runner | 3 |
| Evo.Sim | 3 |

| Test assembly | Test dosyası |
|---|---|
| Evo.Core.Tests | 28 |
| Evo.Sim.Tests | 29 |
<!-- auto:end -->
