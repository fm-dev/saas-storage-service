using SaasStorage.Application.Common.Erros;
using SaasStorage.Application.Common.Handlers;
using SaasStorage.Application.Interface;
using SaasStorage.Application.Responses;

namespace SaasStorage.Application.Service.Mutations.Document.Create;

public sealed class Handler(IDocumentRepository documentRepository)
    : BaseHandler<Command, DocumentResponse>
{
    protected override async Task<BaseResponse<DocumentResponse>> HandleAsync(
        Command request,
        CancellationToken cancellationToken)
    {
        var validationError = Validations.Validate(request);
        if (validationError is not null)
            return validationError;

        var document = new Domain.Entitty.Document
        {
            UserId = request.UserId,
            Title = request.Title,
            Category = request.Category,
            Description = request.Description,
            FileName = request.FileName,
            ObjectKey = request.ObjectKey,
            BucketName = request.BucketName,
            MimeType = request.MimeType,
            FileSize = request.FileSize
        };

        var created = await documentRepository.CreateDocumentAsync(document, cancellationToken);
        return created is null
            ? Errors.CreateDocument.DuplicateStorageLocation()
            : BaseResponse<DocumentResponse>.Success(created, "Document created successfully.");
    }
}
