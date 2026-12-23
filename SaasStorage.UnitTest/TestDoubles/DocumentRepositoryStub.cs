using SaasStorage.Application.Interface;
using SaasStorage.Application.Responses;
using SaasStorage.Domain.Entitty;

namespace SaasStorage.UnitTest.TestDoubles;

internal sealed class DocumentRepositoryStub : IDocumentRepository
{
    public IReadOnlyList<DocumentResponse> Result { get; init; } = [];
    public DocumentResponse? CreateResult { get; init; }
    public Document? LastCreatedDocument { get; private set; }
    public Exception? Failure { get; init; }
    public int CallCount { get; private set; }
    public ulong LastUserId { get; private set; }
    public int LastOffset { get; private set; }
    public int LastPageSize { get; private set; }
    public CancellationToken LastToken { get; private set; }

    public Task<DocumentResponse?> CreateDocumentAsync(Document document, CancellationToken cancellationToken)
    {
        CallCount++;
        LastCreatedDocument = document;
        LastToken = cancellationToken;

        return Failure is null
            ? Task.FromResult(CreateResult)
            : Task.FromException<DocumentResponse?>(Failure);
    }

    public Task<IReadOnlyList<DocumentResponse>> GetDocumentsAsync(
        ulong userId, int offset, int pageSize, CancellationToken cancellationToken)
    {
        CallCount++;
        LastUserId = userId;
        LastOffset = offset;
        LastPageSize = pageSize;
        LastToken = cancellationToken;

        return Failure is null
            ? Task.FromResult(Result)
            : Task.FromException<IReadOnlyList<DocumentResponse>>(Failure);
    }
}
