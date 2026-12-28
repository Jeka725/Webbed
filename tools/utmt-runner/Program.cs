using System.IO;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using UndertaleModLib;
using UndertaleModLib.Util;

// Консольный runner: применяет UTMT-скрипт (.csx) к data.win и сохраняет результат.
// Использование: dotnet run --project tools/utmt-runner -- <data.win> <script.csx> [output.win]

if (args.Length < 2)
{
    Console.Error.WriteLine("Использование: UtmtRunner <data.win> <script.csx> [output.win]");
    Environment.Exit(2);
}

string dataWinPath = Path.GetFullPath(args[0]);
string scriptPath = Path.GetFullPath(args[1]);
string outputPath = args.Length >= 3 ? Path.GetFullPath(args[2]) : dataWinPath;

if (!File.Exists(dataWinPath))
{
    Console.Error.WriteLine($"ОШИБКА: data.win не найден: {dataWinPath}");
    Environment.Exit(1);
}
if (!File.Exists(scriptPath))
{
    Console.Error.WriteLine($"ОШИБКА: скрипт не найден: {scriptPath}");
    Environment.Exit(1);
}

Console.WriteLine($"Загрузка data.win: {dataWinPath} ({new FileInfo(dataWinPath).Length} байт)");

UndertaleData data;
using (var stream = File.OpenRead(dataWinPath))
{
    data = UndertaleIO.Read(stream);
}
Console.WriteLine($"data.win загружен. Расширений (EXTN): {data.Extensions?.Count ?? 0}");

var globals = new RunnerGlobals(data, dataWinPath, Console.WriteLine);

Console.WriteLine($"Выполнение скрипта: {scriptPath}");
string scriptText = "#line 1 \"" + scriptPath + "\"\n" + File.ReadAllText(scriptPath);
var options = ScriptingUtil.CreateDefaultScriptOptions()
    .WithFilePath(scriptPath)
    .WithFileEncoding(System.Text.Encoding.UTF8);

try
{
    await CSharpScript.EvaluateAsync(scriptText, options, globals, typeof(RunnerGlobals));
}
catch (Exception ex)
{
    Console.Error.WriteLine("ОШИБКА выполнения скрипта: " + ScriptingUtil.PrettifyException(ex));
    Environment.Exit(1);
}

Console.WriteLine($"Сохранение data.win: {outputPath}");
using (var stream = File.Create(outputPath))
{
    UndertaleIO.Write(stream, data);
}

Console.WriteLine("Готово. Расширений (EXTN) после патча: " + (data.Extensions?.Count ?? 0));
Console.WriteLine($"Размер результата: {new FileInfo(outputPath).Length} байт");

/// <summary>Минимальные глобалы для выполнения UTMT-скриптов.</summary>
sealed class RunnerGlobals
{
    public RunnerGlobals(UndertaleData data, string filePath, Action<string> log)
    {
        Data = data;
        FilePath = filePath;
        _log = log;
    }

    public UndertaleData Data { get; }
    public string FilePath { get; }
    private readonly Action<string> _log;

    public void ScriptMessage(string message) => _log(message);
    public void ScriptWarning(string message) => _log("[ПРЕДУПРЕЖДЕНИЕ] " + message);
    public void ScriptError(string error, string title = "Error", bool SetConsoleText = true)
        => throw new Exception(error);
    public void SetProgressBar(string message, string status, double progressValue, double maxValue)
        => _log(status);
    public void StartProgressBarUpdater() { }
    public System.Threading.Tasks.Task StopProgressBarUpdater() => System.Threading.Tasks.Task.CompletedTask;
    public int GetProgress() => 0;
    public void IncrementProgress() { }
    public void HideProgressBar() { }
    public bool ScriptQuestion(string message) => true;
    public string? PromptChooseDirectory() => Path.GetDirectoryName(FilePath);
    public void DisableAllSyncBindings() { }
    public System.Action<System.Action> MainThreadAction => static (f) => f();
}
