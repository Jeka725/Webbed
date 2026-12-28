ScriptMessage("PATCH_SCRIPT_V2_MARKER_START");
// Патч data.win: нейтрализует расширение GOG.gml.
// Заменяет код каждой функции gog_* на заглушку return 0; / return "";
// и очищает EXTN, чтобы раннер не пытался загрузить GOG.gml.dll (которой нет на Android).
//
// Важно: Data.Functions может быть null (FUNC-чанк отсутствует), поэтому функции gog_*
// берём из списков расширений (Data.Extensions[].Files[].Functions).
// Также строим GlobalDecompileContext с не-null GlobalFunctions, чтобы избежать
// BuildGlobalFunctionCache (он падает NullReferenceException при null Data.Functions).

// Избегаем NRE в BuildGlobalFunctionCache: передаём пустой кэш глобальных функций.
var globalFunctions = new Underanalyzer.Decompiler.GlobalFunctions();
var decompileContext = new UndertaleModLib.Decompiler.GlobalDecompileContext(Data, globalFunctions);
var importGroup = new UndertaleModLib.Compiler.CodeImportGroup(Data, decompileContext);

// Собираем объекты функций gog_* и типы возврата.
// Источники: списки расширений (основное) + Data.Functions (если не null).
var stringFunctions = new System.Collections.Generic.HashSet<string>();
var gogFunctions = new System.Collections.Generic.List<UndertaleModLib.Models.UndertaleFunction>();

void ConsiderFunction(UndertaleModLib.Models.UndertaleFunction fn)
{
    if (fn is null) return;
    var name = fn.Name?.Content;
    if (name is null || !name.StartsWith("gog_")) return;
    if (!gogFunctions.Any(f => f.Name?.Content == name))
        gogFunctions.Add(fn);
    if (fn.RetType == UndertaleModLib.Models.UndertaleExtensionVarType.String)
        stringFunctions.Add(name);
}

if (Data.Extensions is not null)
{
    foreach (var ext in Data.Extensions)
    {
        if (ext?.Files is null) continue;
        foreach (var file in ext.Files)
        {
            if (file?.Functions is null) continue;
            foreach (var fn in file.Functions)
                ConsiderFunction(fn);
        }
    }
}

if (Data.Functions is not null)
{
    foreach (var fn in Data.Functions)
        ConsiderFunction(fn);
}

ScriptMessage($"Найдено функций gog_*: {gogFunctions.Count}");

// Заменяем код каждой gog_* функции на заглушку.
int replaced = 0;
int skipped = 0;

if (Data.Code is not null)
{
    foreach (var func in gogFunctions)
    {
        var name = func.Name?.Content;

        // Ищем code entry: сначала по имени, затем по инструкции FirstAddress.
        UndertaleModLib.Models.UndertaleCode codeEntry = null;

        if (name is not null && Data.Code.ByName(name) is UndertaleModLib.Models.UndertaleCode byNameEntry)
        {
            codeEntry = byNameEntry;
        }

        if (codeEntry is null && func.FirstAddress is not null)
        {
            foreach (var code in Data.Code)
            {
                if (code?.ParentEntry is not null) continue;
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
