using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

public static class ApiClient
{
    private static readonly HttpClient httpClient = new HttpClient();
    public static string baseUrl = "https://download-mods.n-n8825.workers.dev";
    public static async Task<List<ModFileInfo>> GetDataAsync()
    {
        // GETリクエストを送信
        var url = baseUrl + "/list";
        var response = await httpClient.GetAsync(url);
        // レスポンスの内容を文字列として取得
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        // JSON文字列をオブジェクトにデシリアライズ
        var data = JsonSerializer.Deserialize<ModFileList>(
            json,
            new JsonSerializerOptions
            { 
                PropertyNameCaseInsensitive = true
            }
        );
        // ModFileListオブジェクトを返す
        return data?.Files ?? new List<ModFileInfo>();
    }
    public static async Task DownloadJarWithProgressAsync(string fileName,string savePath,IProgress<double>? progress = null)
    {
        var url = baseUrl + "/download?key=" + Uri.EscapeDataString(fileName); ;
        using var response = await httpClient.GetAsync(
            url,
            HttpCompletionOption.ResponseHeadersRead
        );
        response.EnsureSuccessStatusCode();

        var total = response.Content.Headers.ContentLength ?? -1L;
        var canReport = total != -1 && progress != null;

        await using var input = await response.Content.ReadAsStreamAsync();
        await using var output = File.Create(savePath);

        var buffer = new byte[81920];
        long readTotal = 0;

        while (true)
        {
            var read = await input.ReadAsync(buffer);
            if (read == 0) break;

            await output.WriteAsync(buffer.AsMemory(0, read));
            readTotal += read;

            if (canReport)
            {
                progress!.Report((double)readTotal / total);
            }
        }
    }

}
