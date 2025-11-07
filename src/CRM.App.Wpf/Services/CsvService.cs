using System.Globalization;
using System.Text;
using CRM.Data;
using CRM.Domain.Enums;
using CRM.Domain.Models;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace CRM.App.Wpf.Services;

/// <summary>
/// Импорт/экспорт данных в CSV для товарных групп и синонимов.
/// </summary>
public class CsvService
{
    private readonly WarehouseDbContext _context;

    public CsvService(WarehouseDbContext context)
    {
        _context = context;
    }

    public async Task ExportProductsAsync(string filePath)
    {
        var products = await _context.ProductGroups
            .Include(p => p.Aliases)
            .AsNoTracking()
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Id,Type,UnifiedName,Brand,Model,Sku,Unit,MinStock,IsArchived,Alias");

        foreach (var product in products)
        {
            var aliases = product.Aliases.Count == 0
                ? string.Empty
                : string.Join('|', product.Aliases.Select(a => a.Alias.Replace('"', '\'')));

            sb.AppendLine(string.Join(',',
                product.Id,
                product.Type.ToString().ToLowerInvariant(),
                Escape(product.UnifiedName),
                Escape(product.Brand),
                Escape(product.Model),
                Escape(product.Sku),
                Escape(product.Unit),
                product.MinStock,
                product.IsArchived ? 1 : 0,
                Escape(aliases)));
        }

        await File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8);
    }

    public async Task<int> ImportProductsAsync(string filePath, bool updateExisting = true)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Файл не найден", filePath);
        }

        var lines = await File.ReadAllLinesAsync(filePath, Encoding.UTF8);
        if (lines.Length <= 1) return 0;

        var importedCount = 0;

        for (int i = 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line)) continue;

            var columns = ParseCsvLine(line);
            if (columns.Length < 10) continue;

            var unifiedName = columns[2];
            if (string.IsNullOrWhiteSpace(unifiedName)) continue;

            var type = Enum.TryParse<ProductType>(columns[1], true, out var parsedType)
                ? parsedType
                : ProductType.Radio;

            ProductGroup? product = null;
            if (updateExisting)
            {
                product = await _context.ProductGroups.FirstOrDefaultAsync(p => p.UnifiedName == unifiedName);
            }

            if (product == null)
            {
                product = new ProductGroup { UnifiedName = unifiedName };
                _context.ProductGroups.Add(product);
            }

            product.Type = type;
            product.Brand = EmptyToNull(columns[3]);
            product.Model = EmptyToNull(columns[4]);
            product.Sku = EmptyToNull(columns[5]);
            product.Unit = string.IsNullOrWhiteSpace(columns[6]) ? "шт" : columns[6];
            product.MinStock = int.TryParse(columns[7], out var minStock) ? minStock : 0;
            product.IsArchived = columns[8] == "1";

            importedCount++;

            var aliasColumn = columns[9];
            if (!string.IsNullOrWhiteSpace(aliasColumn))
            {
                var aliases = aliasColumn.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                foreach (var alias in aliases)
                {
                    if (product.Aliases.All(a => !string.Equals(a.Alias, alias, StringComparison.OrdinalIgnoreCase)))
                    {
                        product.Aliases.Add(new ProductAlias
                        {
                            Alias = alias,
                            NormalizedAlias = Normalize(alias)
                        });
                    }
                }
            }
        }

        await _context.SaveChangesAsync();
        return importedCount;
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (value.Contains(',') || value.Contains('"'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }

    private static string? EmptyToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    private static string[] ParseCsvLine(string line)
    {
        var parser = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++; // пропустить экранированную кавычку
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == ',' && !inQuotes)
            {
                parser.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }

        parser.Add(current.ToString());
        return parser.ToArray();
    }

    private static string Normalize(string alias)
    {
        if (string.IsNullOrWhiteSpace(alias)) return string.Empty;
        var s = alias.Trim().ToLowerInvariant();
        s = s.Replace('ё', 'е');

        var sb = new StringBuilder(s.Length);
        foreach (var ch in s)
        {
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(ch);
            }
        }

        return sb.ToString();
    }
}
