using SaasStorage.Application.Common.Erros;
using SaasStorage.Application.Common.Handlers;
using SaasStorage.Application.Interface;
using SaasStorage.Application.Responses;

namespace SaasStorage.Application.Service.Query.Document.List;

public sealed class Handler(IDocumentRepository documentRepository)
    : BaseHandler<Query, IReadOnlyList<DocumentResponse>>
{
    protected override async Task<BaseResponse<IReadOnlyList<DocumentResponse>>> HandleAsync(
        Query request,
        CancellationToken cancellationToken)
    {
        if (request.UserId == 0)
            return Errors.InqueryDocuments.InvalidUserId();
        if (request.Page < 1)
            return Errors.InqueryDocuments.InvalidPage();
        if (request.PageSize is < 1 or > 100)
            return Errors.InqueryDocuments.InvalidPageSize();

        var offset = (long)(request.Page - 1) * request.PageSize;
        if (offset > int.MaxValue)
            return Errors.InqueryDocuments.PageOffsetTooLarge();

        var documents = await documentRepository.GetDocumentsAsync(
            request.UserId, (int)offset, request.PageSize, cancellationToken);

        return BaseResponse<IReadOnlyList<DocumentResponse>>.Success(documents);
    }
}
