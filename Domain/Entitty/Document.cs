namespace SaasStorage.Domain.Entitty;

public sealed class Document
{
    public ulong Id { get; set; }
    public ulong UserId { get; set; }
    public required string Title { get; set; }
    public required string Category { get; set; }
    public string? Description { get; set; }
    public required string FileName { get; set; }
    public required string ObjectKey { get; set; }
    public required string BucketName { get; set; }
    public required string MimeType { get; set; }
    public ulong FileSize { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
