using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        RunAsync().GetAwaiter().GetResult();
    }

    static async Task RunAsync()
    {
        // Windowsフォームアプリケーションの初期化
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // フォルダ選択ダイアログを表示する
        using var dialog = new FolderBrowserDialog()
        {
            Description = "modsフォルダを選択"
        };

        // ダイアログがキャンセルされた場合、処理を終了する
        if (dialog.ShowDialog() != DialogResult.OK) return;

        // modsフォルダ内の.jarファイルを取得する
        string modPath = dialog.SelectedPath;
        string[] modFiles = Array.Empty<string>();

        // アクセス権限の問題でフォルダにアクセスできない場合に備えて例外処理を行う
        try
        {
            modFiles = Directory.GetFiles(modPath, "*.jar", SearchOption.TopDirectoryOnly);
        }
        catch (UnauthorizedAccessException)
        {
            Console.WriteLine("[ERROR]：指定されたフォルダにアクセスできませんでした。");
            return;
        }
        // 選択したMODフォルダパスをコンソールに表示する
        Console.WriteLine($"[INFO]：選択されたmodsフォルダのパス：{modPath}");

        // Cloudflareからapi経由でmodファイルの情報を取得する
        var modsInfo = await ApiClient.GetDataAsync();

        // 取得したmodファイル情報とmodsフォルダ内のmodファイルを比較する
        int missingCount = 0;
        foreach (var modInfo in modsInfo)
        {
            var matchingFile = Array.Find(modFiles, file => Path.GetFileName(file) == modInfo.key);
            // modsフォルダ内に存在しなければコンソールにエラー分を表示し、Cloudflareからダウンロードする
            if (matchingFile == null)
            {
                missingCount++;
                // MODが新規追加ではなく更新であった場合の処理
                var isUpdate = Array.Find(modFiles, file => PickModName(Path.GetFileName(file)) == PickModName(modInfo.key));
                if (isUpdate !=null)
                {
                    // 古いバージョンのファイルを削除する
                    File.Delete(isUpdate);
                }
                // 進捗表示付きでダウンロードを実行する
                await ApiClient.DownloadJarWithProgressAsync(
                    fileName: modInfo.key,
                    savePath: Path.Combine(modPath, modInfo.key),
                    progress: new Progress<double>(percent =>
                    {
                        Console.Write($"\r[INFO]：{modInfo.key} が見つかりませんでした。ダウンロードしています... [{percent:P1}]   ");
                    })
                );
                // ダウンロード完了後に改行
                Console.WriteLine();
            }
        }
        // 結果表示(カウント数が0か否かで追加分が変化するように)
        string addContent;
        if (missingCount == 0)
        {
            addContent = "更新・追加されたMODはありませんでした。";
        }
        else
        {
            addContent = $"{missingCount} 個のMODを更新・追加しました。";
        }
        Console.WriteLine($"[INFO]：処理が完了しました。{addContent}");
        Console.WriteLine($"[INFO]：いずれかのキーを押すと終了します...");
        Console.ReadKey(true);
    }

    static String PickModName(string fileName)
    {
        // 拡張子削除
        fileName = Path.GetFileNameWithoutExtension(fileName);
        // MCバージョン-MODバージョン を削除
        fileName = Regex.Replace(fileName, @"\s*v?\d+(\.\d+)+\s*-\s*v?\d+(\.\d+)+$", "");
        // 単一バージョン（1.21.1.jar みたいなの）削除
        fileName = Regex.Replace(fileName, @"\s*v?\d+(\.\d+)+$", "");
        // 正規化
        fileName = Regex.Replace(fileName, @"[_\-.]+", "");
        return fileName.ToLower();
    }
}