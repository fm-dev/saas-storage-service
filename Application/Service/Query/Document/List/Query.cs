using System.ComponentModel;
using MediatR;
using SaasStorage.Application.Responses;

namespace SaasStorage.Application.Service.Query.Document.List;

public class Query(ulong userId, int page = 1, int pageSize = 20)
    : IRequest<BaseResponse<IReadOnlyList<DocumentResponse>>>
{
    public ulong UserId { get; } = userId;

    [DefaultValue(1)]
    public int Page { get; } = page;

    [DefaultValue(20)]
    public int PageSize { get; } = pageSize;
}
