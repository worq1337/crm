using System;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

class Program
{
    static void Main()
    {
        var path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "/.nuget/packages/lottiesharp/1.0.0/lib/net461/LottieSharp.dll";
        using var fs = File.OpenRead(path);
        using var pe = new PEReader(fs);
        var reader = pe.GetMetadataReader();
        foreach (var typeHandle in reader.TypeDefinitions)
        {
            var type = reader.GetTypeDefinition(typeHandle);
            var name = reader.GetString(type.Name);
            var ns = reader.GetString(type.Namespace);
            if (name == "LottieAnimationView")
            {
                Console.WriteLine($"Type: {ns}.{name}");
                foreach (var methodHandle in type.GetMethods())
                {
                    var method = reader.GetMethodDefinition(methodHandle);
                    var methodName = reader.GetString(method.Name);
                    Console.WriteLine($"Method: {methodName}");
                }
                foreach (var propertyHandle in type.GetProperties())
                {
                    var property = reader.GetPropertyDefinition(propertyHandle);
                    var propName = reader.GetString(property.Name);
                    Console.WriteLine($"Property: {propName}");
                }
            }
        }
    }
}
