using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using RealmOfInk.Tests;

internal static class Program
{
    private static int Main(string[] args)
    {
        int passed=0, failed=0;
        StringBuilder cases = new StringBuilder();
        foreach (var test in SpaceCases.All())
        {
            Stopwatch watch = Stopwatch.StartNew();
            string error = null;
            try { test.Value(); ++passed; }
            catch (Exception exception) { ++failed; error = exception.ToString(); }
            watch.Stop();
            Console.WriteLine((error == null ? "PASS " : "FAIL ")+test.Key+(error == null ? "" : "\n"+error));
            cases.Append("<testcase name=\"").Append(Escape(test.Key)).Append("\" time=\"")
                .Append(watch.Elapsed.TotalSeconds.ToString("F6",System.Globalization.CultureInfo.InvariantCulture)).Append("\">");
            if (error != null) cases.Append("<failure>").Append(Escape(error)).Append("</failure>");
            cases.AppendLine("</testcase>");
        }
        if (args.Length > 0)
        {
            string target = Path.GetFullPath(args[0]);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.WriteAllText(target,"<?xml version=\"1.0\" encoding=\"utf-8\"?><testsuite name=\"StandaloneSpaceMath\" tests=\""+(passed+failed)+"\" failures=\""+failed+"\">"+cases+"</testsuite>");
        }
        Console.WriteLine("Standalone C# tests: "+passed+" passed, "+failed+" failed.");
        return failed == 0 ? 0 : 1;
    }

    private static string Escape(string value)
    { return value.Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;").Replace("\"","&quot;"); }
}
