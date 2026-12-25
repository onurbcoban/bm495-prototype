# bm495-prototype-onur

BM495 Bitirme Projesi "Evrimsel Algoritmalar ile Kendi Kendine Yürümeyi Öğrenen 3D Yaratık Simülasyonu" için prototip.

Amaç, SRS ve SDD'deki varsayımları D1–D6 deneyleriyle sınamak ve sunum için grafik, tablo ve video üretmek. Deney sonuçları [docs/bulgular.md](docs/bulgular.md), kararlar [docs/kararlar.md](docs/kararlar.md) dosyasında.

## Gereksinimler

- Unity 6000.6.12f1
- Windows 10/11 (64 bit)

## Testler

Unity editöründe proje açıkken komut satırından test çalışmaz; önce editörü kapatın.

```bash
UNITY="C:/Users/onurb/Desktop/Unity/6000.6.12f1/Editor/Unity.exe"
"$UNITY" -batchmode -projectPath unity/CreatureEvo -runTests -testPlatform EditMode -testResults "$(pwd)/TestResults/editmode.xml" -logFile TestResults/editmode.log
"$UNITY" -batchmode -projectPath unity/CreatureEvo -runTests -testPlatform PlayMode -testResults "$(pwd)/TestResults/playmode.xml" -logFile TestResults/playmode.log
```

Çıkış kodu 0 ise testler geçti, 2 ise başarısız test var.

## Deney çalıştırma

Deneyler editörde değil, ekransız build'de koşar. Build de editör kapalıyken alınır ve kod değiştikçe yenilenmelidir.

```bash
"$UNITY" -batchmode -quit -projectPath unity/CreatureEvo -buildWindows64Player "$(pwd)/Builds/CreatureEvo.exe" -logFile TestResults/build.log
Builds/CreatureEvo.exe -batchmode -nographics -logFile TestResults/player.log -config deney.json -out experiments/out
```

`deney.json` yalnızca varsayılandan farklı ayarları içerir; `id` zorunludur. Örnek:

```json
{ "id": "deneme", "seed": 1, "population_size": 20, "generations": 5 }
```

D1, D2 ve D3'ün bütün koşularını `python tools/deney.py d1` (d2 ve d3 için ayrıca `--solver-iterations N`) başlatır; build'i kendisi yeniler. Sonuç tablolarını `python tools/ozet.py d1` (d2, d3) yazar.

Sonuçlar `experiments/out/` altında, deneyin adı, tohumu ve başlama saatiyle açılan klasöre yazılır: `generations.csv`, `individuals.csv`, `best/` (her neslin en iyi genomu) ve ayarların kopyası `config.json`. Çıkış kodu 0 ise deney bitti, 1 ise hata var; ayrıntısı günlük dosyasında.
