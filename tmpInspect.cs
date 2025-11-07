using System;
using System.Reflection;
class Program
{
    static void Main()
    {
        var asm = Assembly.LoadFrom(Environment.ExpandEnvironmentVariables("%HOME%/.nuget/packages/lottiesharp/1.0.0/lib/net461/LottieSharp.dll"));
        var type = asm.GetType("LottieSharp.LottieAnimationView");
        Console.WriteLine(type);
        foreach (var prop in type.GetProperties())
        {
            Console.WriteLine($"PROP {prop.Name} : {prop.PropertyType}");
        }
        foreach (var field in type.GetFields())
        {
            Console.WriteLine($"FIELD {field.Name}");
        }
        foreach (var method in type.GetMethods())
        {
            if (method.DeclaringType == type)
                Console.WriteLine($"METHOD {method.Name}");
        }
    }
}
