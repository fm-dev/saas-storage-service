using MediatR;
using SaasStorage.Application.Common.Handlers;
using SaasStorage.Application.Responses;

internal static class BaseHandlerChecks
{
    public static async Task RunAsync()
    {
        var handler = new ProbeHandler();
        using var cancellation = new CancellationTokenSource();
        var result = await handler.Handle(new ProbeRequest("handled"), cancellation.Token);
        if (result.Data != "handled" || !result.Status || result.ResponseMessage != "Probe succeeded" || result.ErrorCode is not null
            || handler.CallCount != 1 || handler.LastToken != cancellation.Token)
            throw new Exception("BaseHandler must forward the request and cancellation token to the derived handler.");

        try
        {
            await handler.Handle(null!, default);
            throw new Exception("BaseHandler accepted a null request.");
        }
        catch (ArgumentNullException) { }
        if (handler.CallCount != 1)
            throw new Exception("A null request reached the derived handler.");

        cancellation.Cancel();
        try
        {
            await handler.Handle(new ProbeRequest("cancelled"), cancellation.Token);
            throw new Exception("BaseHandler accepted an already-cancelled request.");
        }
        catch (OperationCanceledException) { }
        if (handler.CallCount != 1)
            throw new Exception("An already-cancelled request reached the derived handler.");

        var failure = await handler.Handle(new ProbeRequest("failure"), default);
        if (failure.Status || failure.Data is not null || failure.ResponseMessage != "Business failure"
            || failure.ErrorCode != "ssmf-404-1005")
            throw new Exception("BaseHandler must preserve an error response returned by the derived handler.");

        var invalid = await handler.Handle(new ProbeRequest("invalid"), default);
        if (invalid.Status || invalid.Data is not null || !invalid.ResponseMessage.Contains("Invalid input")
            || invalid.ErrorCode != "ssmf-400-1000")
            throw new Exception("Known validation errors must become an error base response.");

        try
        {
            await handler.Handle(new ProbeRequest("unexpected"), default);
            throw new Exception("BaseHandler swallowed an unexpected system error.");
        }
        catch (InvalidOperationException exception) when (exception.Message == "Internal failure details") { }

        Console.WriteLine("Passed: success/error response forwarding, validation error conversion, cancellation, and unexpected-error propagation.");
    }

    private sealed record ProbeRequest(string Value) : IRequest<BaseResponse<string>>;

    private sealed class ProbeHandler : BaseHandler<ProbeRequest, string>
    {
        public int CallCount { get; private set; }
        public CancellationToken LastToken { get; private set; }

        protected override Task<BaseResponse<string>> HandleAsync(ProbeRequest request, CancellationToken cancellationToken)
        {
            CallCount++;
            LastToken = cancellationToken;
            if (request.Value == "failure")
                return Task.FromResult(BaseResponse<string>.Error("Business failure", 404, 1005));
            if (request.Value == "invalid")
                throw new ArgumentOutOfRangeException(nameof(request.Value), "Invalid input");
            if (request.Value == "unexpected")
                throw new InvalidOperationException("Internal failure details");

            return Task.FromResult(BaseResponse<string>.Success(request.Value, "Probe succeeded"));
        }
    }
}
