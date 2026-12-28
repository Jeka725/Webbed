import sys, struct

src = sys.argv[1] if len(sys.argv) > 1 else "game_files/data.win"
dst = sys.argv[2] if len(sys.argv) > 2 else "build/data.win.patched"

data = bytearray(open(src, "rb").read())
orig_len = len(data)

# Найдём чанк EXTN и строку GOG.gml.dll (ASCII и UTF-16LE)
extn_off = data.find(b"EXTN")
gog_ascii = data.find(b"GOG.gml.dll")
gog_utf16 = data.find("GOG.gml.dll".encode("utf-16-le"))

print(f"data.win size: {orig_len}")
print(f"EXTN chunk at: {extn_off}")
print(f"GOG.gml.dll ASCII at: {gog_ascii}")
print(f"GOG.gml.dll UTF16 at: {gog_utf16}")

patched = 0
# Обнуляем имя расширения (ASCII), сохраняя длину — раннер не найдёт DLL
if gog_ascii != -1:
    data[gog_ascii:gog_ascii + len(b"GOG.gml.dll")] = b"\x00" * len(b"GOG.gml.dll")
    patched += 1
    print("NULLed ASCII GOG.gml.dll filename")
if gog_utf16 != -1:
    data[gog_utf16:gog_utf16 + len("GOG.gml.dll".encode("utf-16-le"))] = b"\x00" * len("GOG.gml.dll".encode("utf-16-le"))
    patched += 1
    print("NULLed UTF16 GOG.gml.dll filename")

# Дополнительно: обнулим функцию-инициализатор расширения, если есть标记
# Ищем имена gog_* функций и обнуляем их строки (чтобы раннер не регистрировал их)
import re
for m in re.finditer(rb"gog_[A-Za-z0-9_]+", data):
    s, e = m.span()
    data[s:e] = b"\x00" * (e - s)
    patched += 1
print(f"Nulled {patched} gog_* strings")

open(dst, "wb").write(data)
print(f"Wrote patched -> {dst} ({len(data)} bytes)")

# Проверка: GOG.gml.dll должен исчезнуть
chk = open(dst, "rb").read()
print("verify GOG.gml.dll present:", b"GOG.gml.dll" in chk or "GOG.gml.dll".encode("utf-16-le") in chk)
print("verify gog_ present:", b"gog_" in chk)
