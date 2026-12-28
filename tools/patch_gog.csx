// Патч data.win: нейтрализует расширение GOG.gml.
// Заменяет код каждой функции gog_* (хранится в FUNC) на заглушку return 0; / return "";
// и очищает EXTN, чтобы раннер не пытался загрузить GOG.gml.dll (которой нет на Android).

var importGroup = new UndertaleModLib.Compiler.CodeImportGroup(Data);

// Собираем имена gog_* функций и типы возврата из EXTN:
// String -> return "";  Double -> return 0;
var stringFunctions = new System.Collections.Generic.HashSet<string>();
int extFunctionCount = 0;

if (Data.Extensions is not null)
{
    foreach (var ext in Data.Extensions)
    {
        if (ext?.Files is null) continue;
        foreach (var file in ext.Files)
        {
            if (file?.Functions is null) continue;
            foreach (var fn in file.Functions)
            {
                var fnName = fn?.Name?.Content;
                if (fnName is not null && fnName.StartsWith("gog_"))
                {
                    extFunctionCount++;
                    if (fn.RetType == UndertaleModLib.Models.UndertaleExtensionVarType.String)
                        stringFunctions.Add(fnName);
                }
            }
        }
    }
}
ScriptMessage($"Найдено функций gog_* в EXTN: {extFunctionCount}");

// Заменяем код каждой gog_* функции в FUNC на заглушку
int replaced = 0;
int skipped = 0;

if (Data.Functions is not null && Data.Code is not null)
{
    foreach (var func in Data.Functions)
    {
        var name = func?.Name?.Content;
        if (name is null || !name.StartsWith("gog_"))
            continue;

        // Ищем code entry для этой функции.
        // FUNC-запись хранит FirstAddress (инструкция) внутри root code entry.
        // Сначала пробуем поиск по имени, затем — по инструкции FirstAddress.
        UndertaleModLib.Models.UndertaleCode codeEntry = null;

        // 1) Попытка: code entry с тем же именем, что и функция
        if (Data.Code.ByName(name) is UndertaleModLib.Models.UndertaleCode byNameEntry)
        {
            codeEntry = byNameEntry;
        }

        // 2) Если не нашли — ищем root code entry, содержащий FirstAddress функции
        if (codeEntry is null && func.FirstAddress is not null)
        {
            foreach (var code in Data.Code)
            {
                if (code?.ParentEntry is not null)
                    continue; // только root-entries
                if (code.Instructions is not null && code.Instructions.Contains(func.FirstAddress))
                {
                    codeEntry = code;
                    break;
                }
            }
        }

        if (codeEntry is null)
        {
            ScriptMessage("ПРОПУСК (нет code entry): " + name);
            skipped++;
            continue;
        }

        bool isString = stringFunctions.Contains(name);
        string body = isString ? "return \"\";" : "return 0;";
        importGroup.QueueReplace(codeEntry, body);
        replaced++;
        ScriptMessage("ПАТЧ: " + name + " -> " + body);
    }
}

importGroup.Import();

// Очищаем EXTN — раннер больше не будет искать GOG.gml.dll
Data.Extensions?.Clear();

ScriptMessage($"Готово: патчено {replaced}, пропущено {skipped}, расширений осталось: {Data.Extensions?.Count ?? 0}");
