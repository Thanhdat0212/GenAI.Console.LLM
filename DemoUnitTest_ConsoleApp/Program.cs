using System.Text;
using Newtonsoft.Json.Linq;
using System.Net.Http.Headers;

public class Program
{
    static async Task Main()
    {
        string? calculatorPath = FindUpwardFile(AppContext.BaseDirectory, "Calculator.cs");
        if (calculatorPath == null) { Console.WriteLine("Calculator.cs not found"); return; }
        string methodCode = await File.ReadAllTextAsync(calculatorPath, Encoding.UTF8);

        var prompt = "Write a complete xUnit test class in C# for the following code.\n" +
                     "Include: using Xunit; and the full class definition with [Fact] methods.\n" +
                     "Do not use Moq. Just call the method and assert the result.\n" +
                     "Output only valid C# code, no explanation.\n\n" +
                     "Code:\n" + methodCode;

        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(6) };
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "lm-studio");

        var body = new {
            model = "MaziyarPanahi/Mistral-7B-Instruct-v0.3-GGUF",
            messages = new[] { new { role = "user", content = prompt } },
            max_tokens = 400, stream = false, temperature = 0.2
        };

        var json = System.Text.Json.JsonSerializer.Serialize(body);

        Console.WriteLine("Calling LM Studio API at http://localhost:1234 ...");
        try
        {
            var resp = await client.PostAsync("http://localhost:1234/v1/chat/completions",
                                              new StringContent(json, Encoding.UTF8, "application/json"));
            resp.EnsureSuccessStatusCode();
            var text = await resp.Content.ReadAsStringAsync();
            var raw = JObject.Parse(text)["choices"]![0]!["message"]!["content"]!.ToString();
            string unitTestCode = StripCodeFence(raw);

            var unitTestDir = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(calculatorPath)!, "..", "UnitTest"));
            Directory.CreateDirectory(unitTestDir);
            string outFile = Path.Combine(unitTestDir, "UnitTest_Generated.cs");
            await File.WriteAllTextAsync(outFile, unitTestCode, Encoding.UTF8);
            Console.WriteLine($"Saved: {outFile}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error calling LM Studio: {ex.Message}");
            Console.WriteLine("Make sure LM Studio is running and the server is started on port 1234.");
        }
    }

    static string? FindUpwardFile(string start, string name, int max = 8)
    {
        var d = new DirectoryInfo(start);
        for (int i = 0; i < max && d != null; i++, d = d.Parent)
        {
            string c = Path.Combine(d.FullName, name);
            if (File.Exists(c)) return c;
        }
        return null;
    }

    static string StripCodeFence(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return s;
        int a = s.IndexOf("```");
        if (a >= 0)
        {
            int b = s.IndexOf("```", a + 3);
            if (b > a) s = s.Substring(a + 3, b - a - 3);
            s = s.Replace("csharp", "").Replace("cs", "");
        }
        return s.Trim();
    }
}
