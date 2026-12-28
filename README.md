# Webbed — Android-порт (APK)

Сборка нативного Android APK для игры **Webbed** (движок GameMaker Studio 2, майн-версия **2024.14**) через GitHub Actions.

## Содержимое

- `game_files/` — файлы игры: `data.win` (компиляция VM, ~85 МБ) и внешние ассеты (звуки, шрифты, локализации).
- `.github/workflows/build_apk.yml` — workflow сборки GitHub Actions.
- `scripts/build_apk.sh` — локальный сценарий сборки (дублирует workflow).

## Как собирать

###Автоматически (GitHub Actions)

1. Затальте/обновите файлы игры в `game_files/` (обязательно `game_files/data.win`).
2. Запустите workflow:
   - автоматически — при push в `main`;
   - вручную — **Actions → Build Webbed Android APK → Run workflow**.
3. По окончании скачайте **Webbed_Android.apk** из артефактов (**Artifacts**) выполненного workflow.

###Локально

```bash
./scripts/build_apk.sh '/path/to/2024.14.apk'
```

Требуются: Java (JDK 17+), `apktool`, `zipalign`, `apksigner`, `keytool`.
Шаблон APK `2024.14.apk` берётся из репозитория [GameMaker-Mobiler](https://github.com/znm2500/GameMaker-Mobiler)
(`GMS2 APK/2024.14.apk`) — чистый раннер GameMaker 2024.14.

## Пайплайн сборки

1. `apktool d` — разборка шаблона APK.
2. Настройка имени/версии приложения.
3. Внедрение `data.win` → `assets/game.droid` и внешних ассетов в `assets/`.
4. `apktool b` — сборка.
5. `zipalign -f -p 4` — выравнивание.
6. `apksigner sign` — подпись тестовым ключом.
7. Загрузка `Webbed_Android.apk` в Artifacts.

## Примечания

- Версия раннера выбрана по структуре `data.win`: наличие чанка **AGRP** (audio groups)
  указывает на GameMaker **2024.14**.
- Подпись — тестовый ключ (Debug). Для релиза нужен собственный ключ и внутренняя
  подпись/ключ; подмена ключа на уже установленное приложение невозможна.
