# Webbed → Android: итог разбора (APK-порт невозможен)

Попытка собрать нативный Android APK из файлов Windows-версии **Webbed** (Sbug Games, GameMaker).
Итог: **тупик по фундаментальной причине — игра собрана с YoYo Compiler (YYC), кода в `data.win` нет.**

## Что проверено

`game_files/data.win` (88 997 584 байт, md5 `a513066a9310d8c2dfe3618c321dcc99`) разобран
пошагово по IFF-чанкам — обход доходит ровно до последнего байта файла, 26 чанков:

```
GEN8 OPTN LANG EXTN SOND AGRP SPRT BGND PATH SCPT GLOB SHDR
FONT TMLN OBJT ACRV SEQN TAGS ROOM DAFL EMBI TPAG TGIN STRG TXTR AUDO
```

Принципиально отсутствуют:

| чанк | что содержит | следствие |
| --- | --- | --- |
| `CODE` | байткод GML | игра нечего исполнять |
| `VARI` | таблица переменных | — |
| `FUNC` | имена функций/событий | — |
| `FEAT` | feature flags (2022.8+) | игра старше 2022.8 |

Это хрестоматийный признак **YYC**-сборки: GML транспилируется в C++ и компилируется в машинный
x86 внутри `game.exe`, а в `data.win` остаются только ассеты (спрайты, комнаты, звук, строки).
В VM-сборке `CODE`/`VARI`/`FUNC` присутствуют всегда — порт на Android/PortMaster/gmrunner
делается именно из них.

Источники: вики UndertaleModTool (YYC ⇒ CODE/FUNC/VARI пустые или отсутствуют),
portmaster.games/contribute/porting/engines/gamemaker-studio («портируется только bytecode»),
док gmrunner (`--check` сообщает, что YYC-игру запустить нельзя),
decompiler.com/gamemaker («a YYC archive has no CODE chunk»).

Побочно: прошлая попытка выбрала раннер GameMaker **2024.14** по наличию чанка `AGRP`.
Это неверно — в файле нет `FEAT` (2022.8+) и `UILR` (2024.13), то есть игра эпохи **GMS 2.3.x (2021)**.

## Подтверждение на практике

Workflow `Diagnose Webbed` собирает APK и запускает его на эмуляторе Android 11 (x86_64).
Лог прогона `52393810134` (`build/logcat-52393810134.txt`):

```
I/yoyo: #######!!!!!!! Checking for runner - found assets
I/yoyo: *     GameMaker v1.0.0.32908    *
I/yoyo: Reading File assets/game.droid took 624 ms
I/yoyo: Failed to find asset:game.yydebug
...
I/oom-kill: Out of memory: Killed process 2060 (om.company.game)
            total-vm:15635328kB, anon-rss:1530116kB
W/Code: Bad RIP value.
I/ActivityManager: Process com.company.game (pid 2060) has died: fg TOP
```

Раннер стартует, открывает `game.droid`, уходит в 15 ГБ виртуальной памяти и крашится
нативным кодом + OOM. Снаружи это и выглядит как «вылетает сразу после иконки».

## Что в репозитории осталось

- `.github/workflows/build_apk.yml` — пайплайн сборки APK (apktool + шаблон раннера + zipalign + apksigner).
  Технически исправен, но собирает APK **без кода игры**, поэтому непригоден.
- `.github/workflows/diagnose.yml` — сборка + запуск на эмуляторе + logcat (воспроизводимое доказательство).
- `tools/patch_gog.py` — нейтрализация GOG-расширения в `data.win` (для Windows-сборки под Wine может пригодиться).
- `scripts/build_apk.sh` — то же, что workflow, но локально.
- `game_files/` — файлы игры.

## Что делать вместо APK

1. **Winlator** (Wine + Box86/Box64 + DXVK) — запускает Windows-сборку как есть.
   Ограничение — устройство: нужен Adreno (Turnip) и процессор посерьёзнее; на Mali
   и слабых Unisoc реально 5–15 fps, играть нельзя.
2. **Стриминг с ПК** (Sunshine + Moonlight) — единственный способ получить 60 fps
   на слабом телефоне: игра идёт на ПК, телефон работает экраном.
3. Облачный гейминг (GeForce NOW и т.п.) — если игра есть в каталоге и поддерживается ваш магазин.

Единственный путь к настоящему APK — VM-сборка `data.win`, которой у игры нет.
Такое может сделать только разработчик.
