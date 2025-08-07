using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Collections.Generic;

class Program
{
    static async Task Main(string[] args)
    {
        var tasksDir = "tasks";
        var outputsDir = "outputs";
        var geminiCommand = "gemini"; // Assuming 'gemini' is in the PATH

        if (!Directory.Exists(tasksDir))
        {
            Console.WriteLine($"Error: Tasks directory '{tasksDir}' not found.");
            return;
        }

        Directory.CreateDirectory(outputsDir);

        foreach (var taskFile in Directory.EnumerateFiles(tasksDir, "*.md"))
        {
            var taskName = Path.GetFileNameWithoutExtension(taskFile);
            var taskOutputDir = Path.Combine(outputsDir, taskName);
            Directory.CreateDirectory(taskOutputDir);

            Console.WriteLine($"Processing task: {taskName}");

            var prompt = await File.ReadAllTextAsync(taskFile);
            if (string.IsNullOrWhiteSpace(prompt))
            {
                Console.WriteLine($"Task file is empty, skipping: {taskFile}");
                continue;
            }

            Console.WriteLine($"Running gemini-cli for task: {taskName}...");
            var answer = await RunGeminiCliAsync(geminiCommand, prompt);

            var answerFilePath = Path.Combine(taskOutputDir, "answer.md");
            var answerContent = $"## Prompt\n\n{prompt}\n\n## Answer\n\n{answer}";
            await File.WriteAllTextAsync(answerFilePath, answerContent);
            Console.WriteLine($"Answer saved to {answerFilePath}");

            Console.WriteLine("Extracting code blocks...");
            ExtractCodeBlocks(answer, taskOutputDir);
            Console.WriteLine($"Code blocks extracted to {taskOutputDir}");
            Console.WriteLine("----------------------------------------");
        }

        Console.WriteLine("All tasks processed.");
    }

    static async Task<string> RunGeminiCliAsync(string command, string prompt)
    {
        try
        {
            var processStartInfo = new ProcessStartInfo
            {
                FileName = command,
                Arguments = $"\"{prompt}\"", // Pass prompt as an argument
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using (var process = new Process { StartInfo = processStartInfo })
            {
                process.Start();
                var output = await process.StandardOutput.ReadToEndAsync();
                var error = await process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();

                if (process.ExitCode != 0)
                {
                    return $"Error running gemini-cli: {error}";
                }

                return output;
            }
        }
        catch (Exception ex)
        {
            return $"Failed to run gemini-cli. Make sure '{command}' is installed and in your PATH. Error: {ex.Message}";
        }
    }

    static void ExtractCodeBlocks(string text, string outputDir)
    {
        var regex = new Regex(@"```(\w+)?\s*\n(.*?)\n```", RegexOptions.Singleline);
        var matches = regex.Matches(text);
        var fileCount = 0;

        foreach (Match match in matches)
        {
            fileCount++;
            var lang = match.Groups[1].Value.Trim();
            var code = match.Groups[2].Value.Trim();
            var ext = GetExtensionForLanguage(lang);
            var filename = $"code_{fileCount}.{ext}";
            var filePath = Path.Combine(outputDir, filename);

            File.WriteAllText(filePath, code);
        }
    }

    static string GetExtensionForLanguage(string lang)
    {
        return lang.ToLower() switch
        {
            "python" => "py",
            "csharp" => "cs",
            "javascript" => "js",
            "html" => "html",
            "css" => "css",
            "bash" => "sh",
            "shell" => "sh",
            "java" => "java",
            "typescript" => "ts",
            "sql" => "sql",
            _ => "txt",
        };
    }
}
