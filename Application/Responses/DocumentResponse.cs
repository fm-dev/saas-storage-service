namespace SaasStorage.Application.Responses;

public class DocumentResponse
{
    public ulong Id { get; set; }
    public ulong UserId { get; set; }
    public required string Title { get; set; }
    public required string Category { get; set; }
    public string? Description { get; set; }
    public required string FileName { get; set; }
    public required string MimeType { get; set; }
    public ulong FileSize { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
