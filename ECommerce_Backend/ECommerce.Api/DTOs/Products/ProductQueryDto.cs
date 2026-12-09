namespace ECommerce.Api.DTOs.Products;

public class ProductQueryDto
{
    public string? Search { get; set; }

    public int? CategoryId { get; set; }

    public decimal? MinPrice { get; set; }

    public decimal? MaxPrice { get; set; }

    public int? PageNumber { get; set; }

    public int? PageSize { get; set; }

    public string? SortBy { get; set; }

    public string? SortOrder { get; set; }

    public bool? ActiveOnly { get; set; }
}
