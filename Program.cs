using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Karoterra.AupDotNet;
using Karoterra.AupDotNet.ExEdit;
using Karoterra.AupDotNet.ExEdit.Effects;

class Program
{
    static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.Error.WriteLine("使用方法: aup-text-to-json <aupファイルのパス> [出力ディレクトリ]");
            Console.Error.WriteLine("  出力ディレクトリを省略した場合は、aupファイルと同じディレクトリに出力します。");
            return;
        }

        string inputPath = args[0];

        string? outputDir = args.Length >= 2 ? args[1] : null;

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        List<string> aupFiles = new();

        if (Directory.Exists(inputPath))
        {
            var files = Directory.GetFiles(inputPath, "*.aup");
            if (files.Length == 0)
            {
                Console.Error.WriteLine($"ディレクトリ内に .aup ファイルが見つかりません: {inputPath}");
                return;
            }
            aupFiles.AddRange(files);
            if (string.IsNullOrEmpty(outputDir)) outputDir = inputPath;
        }
        else if (File.Exists(inputPath))
        {
            aupFiles.Add(inputPath);
            if (string.IsNullOrEmpty(outputDir)) outputDir = Path.GetDirectoryName(Path.GetFullPath(inputPath));
        }
        else
        {
            Console.Error.WriteLine($"ファイルまたはディレクトリが見つかりません: {inputPath}");
            return;
        }

        Directory.CreateDirectory(outputDir!);

        foreach (var aupFilePath in aupFiles)
        {
            try
            {
                ProcessAup(aupFilePath, outputDir!);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"処理中にエラーが発生しました: {Path.GetFileName(aupFilePath)} - {ex.Message}");
            }
        }
    }

    private static void ProcessAup(string aupFilePath, string outputDir)
    {
        var aup = new AviUtlProject();
        using (var reader = new BinaryReader(File.OpenRead(aupFilePath)))
        {
            aup.Read(reader);
        }

        ExEditProject? exedit = null;
        for (int i = 0; i < aup.FilterProjects.Count; i++)
        {
            if (aup.FilterProjects[i] is RawFilterProject filter && filter.Name == "拡張編集")
            {
                exedit = new ExEditProject(filter);
                aup.FilterProjects[i] = exedit;
                break;
            }
        }
        if (exedit == null)
        {
            Console.Error.WriteLine("拡張編集のデータが見つかりません: " + Path.GetFileName(aupFilePath));
            return;
        }

        List<TextItem> textItems = new();

        for (int objIdx = 0; objIdx < exedit.Objects.Count; objIdx++)
        {
            var obj = exedit.Objects[objIdx];
            if (obj.Chain) continue;

            for (int effectIdx = 0; effectIdx < obj.Effects.Count; effectIdx++)
            {
                var effect = obj.Effects[effectIdx];
                if (effect is TextEffect text)
                {
                    textItems.Add(new TextItem() { startFrame = obj.StartFrame, text = text.Text });
                }
                else if (effect is VideoFileEffect video)
                {
                    Console.Error.WriteLine("動画ファイルエフェクトが含まれています:" + Path.GetFileName(aupFilePath));
                }
            }
        }

        string outputPath = Path.Combine(outputDir, Path.GetFileNameWithoutExtension(aupFilePath) + ".json");
        var options = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = true
        };
        string jsonString = JsonSerializer.Serialize(textItems, options);
        File.WriteAllText(outputPath, jsonString);

        Console.WriteLine($"出力完了: {outputPath}");
    }
}

class TextItem
{
    public uint startFrame { get; set; }
    public string text { get; set; } = "";
}
