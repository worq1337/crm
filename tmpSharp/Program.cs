using System;
using System.Reflection;

class Program
{
    static void Main()
    {
        var asm = Assembly.LoadFrom(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "/.nuget/packages/sharpvectors.wpf/1.8.5/lib/net8.0-windows/SharpVectors.Wpf.dll");
        foreach (var type in asm.GetTypes())
        {
            if (type.Name.Contains("Svg"))
            {
                Console.WriteLine(type.FullName);
            }
        }
    }
}
