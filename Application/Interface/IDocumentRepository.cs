using SaasStorage.Application.Responses;
using SaasStorage.Domain.Entitty;

namespace SaasStorage.Application.Interface;

public interface IDocumentRepository
{
    // Returns null when the bucket/object key is already registered.
    Task<DocumentResponse?> CreateDocumentAsync(Document document, CancellationToken cancellationToken);

    Task<IReadOnlyList<DocumentResponse>> GetDocumentsAsync(
        ulong userId,
        int offset,
        int pageSize,
        CancellationToken cancellationToken);
}
