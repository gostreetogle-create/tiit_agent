using System;
using System.Linq;
using System.Reflection;
var ollamaAsm = Assembly.Load("OllamaSharp");
Console.WriteLine("=== OllamaSharp ===");
foreach (var t in ollamaAsm.GetExportedTypes().OrderBy(t => t.Name))
{
    Console.WriteLine($"  {t.FullName}");
    foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Take(8))
        Console.WriteLine($"    {m.ReturnType.Name} {m.Name}({string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
}
Console.WriteLine();

var anthropicAsm = Assembly.Load("Anthropic.SDK");
Console.WriteLine("=== Anthropic.SDK ===");
foreach (var t in anthropicAsm.GetExportedTypes().Where(t => t.IsPublic).OrderBy(t => t.Name).Take(40))
{
    Console.WriteLine($"  {t.FullName}");
    foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Take(4))
        Console.WriteLine($"    {m.ReturnType.Name} {m.Name}({string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
}
