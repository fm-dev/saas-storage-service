using HotChocolate;
using MediatR;
using SaasStorage.Application.Responses;
using SaasStorage.Application.Service.Mutations.Document.Create;
using SaasStorage.Application.Service.Query.Document.List;

namespace SaasStorage.API.Graphql;

[GraphQLName("Query")]
public sealed class graphql
{
    [GraphQLName("inquerydocuments")]
    public Task<BaseResponse<IReadOnlyList<DocumentResponse>>> GetDocumentsAsync(Query request, ISender sender, CancellationToken cancellationToken) => sender.Send(request, cancellationToken);
}

public sealed class Mutation
{
    [GraphQLName("createdocument")]
    public Task<BaseResponse<DocumentResponse>> CreateDocumentAsync(
        Command request, ISender sender, CancellationToken cancellationToken)
        => sender.Send(request, cancellationToken);
}
