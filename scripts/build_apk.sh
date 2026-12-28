#!/usr/bin/env bash
# Локальная сборка Webbed_Android.apk — дублирует пайплайн .github/workflows/build_apk.yml.
# Требует: java (JDK 17+), apktool, zipalign, apksigner, keytool.
#
# И usage: ./scripts/build_apk.sh [путь_к_шаблону_2024.14.apk]
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

TEMPLATE="${1:-}"
WORK="$ROOT/build"
PROJ="$WORK/apktool-project"
APK_OUT="$WORK/Webbed_Android.apk"

if [ -z "$TEMPLATE" ]; then
  echo "ОШИБКА: укажите путь к шаблону 2024.14.apk, например:"
  echo "  ./scripts/build_apk.sh '/path/to/GMS2 APK/2024.14.apk'"
  exit 1
fi

echo "==> Развёртываем рабочую директорию: $WORK"
rm -rf "$WORK"; mkdir -p "$WORK"

echo "==> apktool: разборка шаблона"
java -jar "$(command -v apktool || echo apktool)" d -f -o "$PROJ" "$TEMPLATE"
# если apktool — это jar, используйте: java -jar apktool.jar d ...

echo "==> Настройка приложения (имя/версия)"
sed -i 's/android:label="[^"]*"/android:label="Webbed"/g' "$PROJ/AndroidManifest.xml" || true
find "$PROJ/res" -name strings.xml -print0 | xargs -0 -r sed -i 's/<string name="app_name">[^<]*<\/string>/<string name="app_name">Webbed<\/string>/g'
sed -i 's/^DisplayName=.*/DisplayName="Webbed"/' "$PROJ/assets/options.ini"
sed -i 's/android:versionName="[^"]*"/android:versionName="1.0.0"/g' "$PROJ/AndroidManifest.xml" || true
[ -f "$PROJ/apktool.yml" ] && sed -i "s/versionName:.*/versionName: '1.0.0'/" "$PROJ/apktool.yml"

echo "==> Внедрение game.droid и ассетов"
mkdir -p "$PROJ/assets"

# Патч data.win: нейтрализовать GOG.gml (требует dotnet + gm-mobiler)
PATCHED_DATA="$WORK/data.win.patched"
if [ -f "$PATCHED_DATA" ]; then
  echo "==> Используется уже патченный data.win: $PATCHED_DATA"
else
  echo "==> Патч data.win: замена gog_* функций на заглушки + очистка EXTN"
  if ! command -v dotnet >/dev/null 2>&1; then
    echo "ПРЕДУПРЕЖДЕНИЕ: dotnet не найден — пропуск патча (используется оригинал data.win)."
    cp game_files/data.win "$PATCHED_DATA"
  else
    if [ ! -d gm-mobiler ]; then
      echo "==> Клонируем GameMaker-Mobiler (UndertaleModLib)"
      git clone --depth 1 https://github.com/znm2500/GameMaker-Mobiler.git gm-mobiler
    fi
    dotnet build tools/utmt-runner/UtmtRunner.csproj -c Release -v minimal
    cp game_files/data.win "$PATCHED_DATA"
    dotnet run --project tools/utmt-runner/UtmtRunner.csproj -c Release --no-build \
      -- game_files/data.win tools/patch_gog.csx "$PATCHED_DATA"
  fi
fi

cp "$PATCHED_DATA" "$PROJ/assets/game.droid"
for f in game_files/*; do
  [ -e "$f" ] || continue
  b=$(basename "$f"); [ "$b" = "data.win" ] && continue
  cp -r "$f" "$PROJ/assets/$b"
done
for d in locale bin data assets; do
  if [ -d "game_files/$d" ]; then rm -rf "$PROJ/assets/$d"; cp -r "game_files/$d" "$PROJ/assets/$d"; fi
done

echo "==> apktool: сборка"
java -jar "$(command -v apktool || echo apktool)" b -f --no-crunch -o "$WORK/unsigned.apk" "$PROJ"

echo "==> zipalign"
zipalign -f -p 4 "$WORK/unsigned.apk" "$WORK/aligned.apk"

echo "==> Подпись тестовым ключом"
keytool -genkeypair -v -keystore "$WORK/webbed-debug.jks" -storetype JKS \
  -keyalg RSA -keysize 2048 -validity 10000 -alias webbed \
  -storepass android -keypass android \
  -dname "CN=Webbed Debug, OU=Dev, O=Webbed, C=RU"

apksigner sign --ks "$WORK/webbed-debug.jks" --ks-key-alias webbed \
  --ks-pass pass:android --key-pass pass:android \
  --in "$WORK/aligned.apk" --out "$APK_OUT"

echo "==> Готово: $APK_OUT"
ls -la "$APK_OUT"
