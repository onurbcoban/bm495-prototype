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
