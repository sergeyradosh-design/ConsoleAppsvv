using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Concurrent;
class Program
{
    static CancellationTokenSource cts = new CancellationTokenSource();
    static ManualResetEventSlim pauseEvent = new ManualResetEventSlim(true);
    static ConcurrentDictionary<string, int> wordStats = new();
    static void Main()
    {
        Console.WriteLine("Enter forbidden words (через пробел):");
        var words = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string targetFolder = "Result";
        Directory.CreateDirectory(targetFolder);
        Task.Run(() => Control());
        SearchAllDrives(words, targetFolder);
        Console.WriteLine("Done!");
        Console.ReadLine();
    }
    static void Control()
    {
        while (true)
        {
            var key = Console.ReadKey(true).Key;

            if (key == ConsoleKey.P)
            {
                pauseEvent.Reset();
                Console.WriteLine("Paused");
            }
            else if (key == ConsoleKey.R)
            {
                pauseEvent.Set();
                Console.WriteLine("Resumed");
            }
            else if (key == ConsoleKey.S)
            {
                cts.Cancel();
                Console.WriteLine("Stopped");
                break;
            }
        }
    }
    static void SearchAllDrives(string[] words, string target)
    {
        var drives = DriveInfo.GetDrives().Where(d => d.IsReady);

        Parallel.ForEach(drives, drive =>
        {
            try
            {
                ProcessDirectory(drive.RootDirectory.FullName, words, target);
            }
            catch { }
        });
    }
    static void ProcessDirectory(string path, string[] words, string target)
    {
        if (cts.Token.IsCancellationRequested) return;
        pauseEvent.Wait();
        try
        {
            foreach (var file in Directory.GetFiles(path))
            {
                ProcessFile(file, words, target);
            }
            foreach (var dir in Directory.GetDirectories(path))
            {
                ProcessDirectory(dir, words, target);
            }
        }
        catch { }
    }
    static void ProcessFile(string filePath, string[] words, string target)
    {
        try
        {
            string text = File.ReadAllText(filePath);
            bool contains = false;
            foreach (var word in words)
            {
                if (text.Contains(word))
                {
                    contains = true;
                    wordStats.AddOrUpdate(word, 1, (k, v) => v + 1);
                    text = text.Replace(word, "*******");
                }
            }
            if (contains)
            {
                string newPath = Path.Combine(target, Path.GetFileName(filePath));
                File.Copy(filePath, newPath, true);
                string modifiedPath = Path.Combine(target, "mod_" + Path.GetFileName(filePath));
                File.WriteAllText(modifiedPath, text);
            }
        }
        catch { }
    }
}
