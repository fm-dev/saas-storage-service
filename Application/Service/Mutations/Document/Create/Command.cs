using MediatR;
using SaasStorage.Application.Responses;

namespace SaasStorage.Application.Service.Mutations.Document.Create;

public sealed record Command(
    ulong UserId,
    string Title,
    string Category,
    string FileName,
    string ObjectKey,
    string BucketName,
    string MimeType,
    ulong FileSize,
    string? Description = null) : IRequest<BaseResponse<DocumentResponse>>;
