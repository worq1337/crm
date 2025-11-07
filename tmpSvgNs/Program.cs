using System;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

class Program
{
    static void Main()
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget/packages/sharpvectors.wpf/1.8.5/lib/net8.0-windows7.0/SharpVectors.Converters.Wpf.dll");
        using var stream = File.OpenRead(path);
        using var peReader = new PEReader(stream);
        var reader = peReader.GetMetadataReader();
        foreach (var handle in reader.GetCustomAttributes(EntityHandle.ModuleDefinition))
        {
            var attribute = reader.GetCustomAttribute(handle);
            var constructor = attribute.Constructor;
            var container = constructor.Kind == HandleKind.MemberReference ? reader.GetMemberReference((MemberReferenceHandle)constructor).Parent : default;
            if (container.Kind == HandleKind.TypeReference)
            {
                var typeRef = reader.GetTypeReference((TypeReferenceHandle)container);
                var name = reader.GetString(typeRef.Name);
                var ns = reader.GetString(typeRef.Namespace);
                if (name.Contains("XmlnsDefinition"))
                {
                    Console.WriteLine($"Attribute: {ns}.{name}");
                    var valueReader = reader.GetCustomAttributeValue(attribute);
                    Console.WriteLine($"Namespace: {valueReader.GetString(0)}");
                    Console.WriteLine($"Assembly: {valueReader.GetString(1)}");
                }
            }
        }
    }
}
