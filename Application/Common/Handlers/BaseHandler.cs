using MediatR;
using SaasStorage.Application.Responses;

namespace SaasStorage.Application.Common.Handlers;

public abstract class BaseHandler<TRequest, TData> : IRequestHandler<TRequest, BaseResponse<TData>>
    where TRequest : IRequest<BaseResponse<TData>>
{
    public async Task<BaseResponse<TData>> Handle(TRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            return await HandleAsync(request, cancellationToken);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BaseResponse<TData>.Error(exception.Message);
        }
    }

    protected abstract Task<BaseResponse<TData>> HandleAsync(TRequest request, CancellationToken cancellationToken);
}
