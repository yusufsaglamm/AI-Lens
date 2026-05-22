# Robot Süpürge Simülasyonu (Java + Swing)

`AI-Lens` deposunun altındaki bağımsız bir örnek projedir. Java 17 ve standart
Swing kütüphanesini kullanır; harici bağımlılık yoktur. Bir odanın içinde
hareket eden robot süpürge, engellerin etrafından dolaşarak zemini temizler ve
bataryası belirli bir seviyenin altına düştüğünde **BFS** (Breadth First Search)
ile en kısa yoldan şarj istasyonuna geri döner.

## Özellikler

- Hücre tabanlı 30×22 oda; çevresinde duvarlar, içinde koltuklar, masalar ve
  vazolar gibi engeller.
- Şarj istasyonu sol üst köşede; istasyona dönüldüğünde batarya otomatik şarj
  edilir.
- Robot için **4 mod**:
  - **Otomatik** – kirli hücreleri tercih eden, ileri giden basit gezgin.
  - **Spiral** – büyüyen kare spiral; engelle karşılaşınca dolaşmayı dener.
  - **Duvar Takip** – sağ-el kuralı ile odanın kenarlarını takip eder.
  - **Manuel** – yön tuşları (↑ ↓ ← →) veya **W/A/S/D** ile robotu siz sürersiniz.
- Düşük batarya algılandığında mod otomatik olarak **Şarja Dönüyor** durumuna
  geçer; BFS ile hesaplanan en kısa yol ekranda mavi çizgi olarak gösterilir.
- Şarj tamamlandığında robot kullanıcının seçtiği moda geri döner.
- Kontrol panelinde başlat/duraklat, sıfırla, hız ayarı, batarya yüzdesi ve
  temizlenen alan yüzdesi yer alır.

## Gereksinimler

- JDK 17 veya üzeri (Temurin/OpenJDK önerilir).

```powershell
java -version
javac -version
```

## Derleme ve Çalıştırma

### Windows

```powershell
cd samples\RobotVacuumSim
.\build.bat
.\run.bat
```

### Linux / macOS

```bash
cd samples/RobotVacuumSim
chmod +x build.sh run.sh
./build.sh
./run.sh
```

`build` betiği derleme çıktısını `out/` klasörüne koyar; `run` betiği ise
gerekirse önce derler ve `com.ailens.robotvac.Main` sınıfını çalıştırır.

## Proje Yapısı

```
samples/RobotVacuumSim/
├── build.bat / build.sh         # javac ile derleme
├── run.bat   / run.sh           # uygulamayı başlatma
├── README.md
└── src/main/java/com/ailens/robotvac/
    ├── Main.java                # giriş noktası (Swing event-dispatch)
    ├── algorithm/
    │   └── PathFinder.java      # BFS en kısa yol
    ├── model/
    │   ├── CellKind.java        # hücre türleri (zemin, duvar, koltuk, …)
    │   ├── Room.java            # oda, temizlik durumu, engeller
    │   └── RoomFactory.java     # örnek oda düzeni
    ├── robot/
    │   ├── Direction.java
    │   ├── Mode.java
    │   └── Robot.java           # davranış / batarya / mod yönetimi
    └── ui/
        ├── ControlPanel.java    # sağdaki kontroller (mod seçimi, vb.)
        ├── MainFrame.java
        └── SimulationPanel.java # oda çizimi + animasyon Timer'ı
```

## Mantık Notları

- Her tick robot bir hücre hareket eder; her hareket bataryadan
  `Robot.STEP_COST` (varsayılan `0.6`) düşer.
- `Robot.LOW_BATTERY_THRESHOLD` (varsayılan `25%`) altına düşülünce
  `PathFinder.shortestPath` ile şarj istasyonuna BFS yolu hesaplanır ve robot
  bu yol boyunca ilerler. Yol kullanıcı tarafından değiştirilmiş bir engel
  yüzünden geçersiz olursa otomatik olarak yeniden hesaplanır.
- Manuel modda **düşük batarya** algılansa bile otomatik şarja dönüş
  tetiklenmez – kullanıcı kontrolü elinde tutar.
- Her temiz hücre `Room.markCleaned` ile işaretlenir; temizlik yüzdesi
  `Room.cleanRatio()` ile UI'ya yansır.

## Lisans

`AI-Lens` ana projesi ile aynı lisans (`License: TBD`).
