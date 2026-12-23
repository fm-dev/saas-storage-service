using MediatR;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SaasStorage.Application.Common.Handlers;
using SaasStorage.Application.Responses;

namespace SaasStorage.UnitTest.Application;

[TestClass]
public sealed class BaseHandlerTests
{
    [TestMethod]
    public async Task Handle_ForwardsRequestAndTokenAndPreservesSuccessResponse()
    {
        var request = new ProbeRequest();
        using var cancellation = new CancellationTokenSource();
        var expected = BaseResponse<string>.Success("result", "Custom success");
        var handler = new ProbeHandler((receivedRequest, receivedToken) =>
        {
            Assert.AreSame(request, receivedRequest);
            Assert.AreEqual(cancellation.Token, receivedToken);
            return Task.FromResult(expected);
        });

        var actual = await handler.Handle(request, cancellation.Token);

        Assert.AreSame(expected, actual);
        Assert.AreEqual(1, handler.CallCount);
    }

    [TestMethod]
    public async Task Handle_PreservesExplicitErrorResponse()
    {
        var expected = BaseResponse<string>.Error("Document not found", 404, 1005);
        var handler = new ProbeHandler((_, _) => Task.FromResult(expected));

        var actual = await handler.Handle(new ProbeRequest(), default);

        Assert.AreSame(expected, actual);
        Assert.IsFalse(actual.Status);
        Assert.AreEqual("ssmf-404-1005", actual.ErrorCode);
    }

    [TestMethod]
    public async Task Handle_RejectsNullBeforeExecutingDerivedHandler()
    {
        var handler = new ProbeHandler((_, _) => Task.FromResult(BaseResponse<string>.Success("result")));

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => handler.Handle(null!, default));

        Assert.AreEqual(0, handler.CallCount);
    }

    [TestMethod]
    public async Task Handle_RejectsCancelledTokenBeforeExecutingDerivedHandler()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var handler = new ProbeHandler((_, _) => Task.FromResult(BaseResponse<string>.Success("result")));

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => handler.Handle(new ProbeRequest(), cancellation.Token));

        Assert.AreEqual(0, handler.CallCount);
    }

    [TestMethod]
    public async Task Handle_ConvertsKnownValidationExceptionToErrorResponse()
    {
        var handler = new ProbeHandler((_, _) => Task.FromException<BaseResponse<string>>(
            new ArgumentOutOfRangeException("page", "Invalid page")));

        var response = await handler.Handle(new ProbeRequest(), default);

        Assert.IsFalse(response.Status);
        Assert.IsNull(response.Data);
        Assert.AreEqual("ssmf-400-1000", response.ErrorCode);
        StringAssert.Contains(response.ResponseMessage, "Invalid page");
    }

    [TestMethod]
    public async Task Handle_PropagatesUnexpectedSystemException()
    {
        var expected = new InvalidOperationException("Database unavailable");
        var handler = new ProbeHandler((_, _) => Task.FromException<BaseResponse<string>>(expected));

        var actual = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => handler.Handle(new ProbeRequest(), default));

        Assert.AreSame(expected, actual);
    }

    [TestMethod]
    public async Task Handle_PropagatesCancellationDuringDerivedHandlerExecution()
    {
        using var cancellation = new CancellationTokenSource();
        var handler = new ProbeHandler((_, token) =>
        {
            cancellation.Cancel();
            return Task.FromCanceled<BaseResponse<string>>(token);
        });

        var exception = await Assert.ThrowsExactlyAsync<TaskCanceledException>(
            () => handler.Handle(new ProbeRequest(), cancellation.Token));

        Assert.AreEqual(cancellation.Token, exception.CancellationToken);
        Assert.AreEqual(1, handler.CallCount);
    }

    private sealed record ProbeRequest : IRequest<BaseResponse<string>>;

    private sealed class ProbeHandler(Func<ProbeRequest, CancellationToken, Task<BaseResponse<string>>> action)
        : BaseHandler<ProbeRequest, string>
    {
        public int CallCount { get; private set; }

        protected override Task<BaseResponse<string>> HandleAsync(ProbeRequest request, CancellationToken cancellationToken)
        {
            CallCount++;
            return action(request, cancellationToken);
        }
    }
}
