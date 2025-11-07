namespace CRM.Domain.DTOs;

/// <summary>
/// DTO для связи комплектующих с рацией
/// </summary>
public class BomLinkDto
{
    public int Id { get; set; }
    public int RadioGroupId { get; set; }
    public int AccessoryGroupId { get; set; }
    public string AccessoryName { get; set; } = string.Empty;
    public string? AccessoryBrand { get; set; }
    public string? AccessoryModel { get; set; }
    public int QuantityPerKit { get; set; }
    public bool Required { get; set; }
    
    // Данные остатков комплектующего
    public int AccessoryOnHand { get; set; }
    public int AccessoryAvailable { get; set; }
}

