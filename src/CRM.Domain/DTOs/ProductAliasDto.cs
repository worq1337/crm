namespace CRM.Domain.DTOs;

/// <summary>
/// DTO для синонима товара
/// </summary>
public class ProductAliasDto
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public string Alias { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
}

