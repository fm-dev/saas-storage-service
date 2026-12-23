using Microsoft.VisualStudio.TestTools.UnitTesting;
using SaasStorage.Application.Responses;
using SaasStorage.Application.Service.Query.Document.List;
using SaasStorage.UnitTest.TestDoubles;

namespace SaasStorage.UnitTest.Application;

[TestClass]
public sealed class DocumentListHandlerTests
{
    [TestMethod]
    public async Task Handle_UsesDefaultFirstPageAndPreservesRepositoryResult()
    {
        IReadOnlyList<DocumentResponse> expected =
        [new()
        {
            Id = 1,
            UserId = 7,
            Title = "Invoice",
            Category = "Finance",
            FileName = "invoice.pdf",
            MimeType = "application/pdf",
            FileSize = 128
        }];
        var repository = new DocumentRepositoryStub { Result = expected };
        var handler = new Handler(repository);
        using var cancellation = new CancellationTokenSource();

        var response = await handler.Handle(new Query(7), cancellation.Token);

        Assert.IsTrue(response.Status);
        Assert.AreEqual("Success", response.ResponseMessage);
        Assert.IsNull(response.ErrorCode);
        Assert.AreSame(expected, response.Data);
        Assert.AreEqual(1, repository.CallCount);
        Assert.AreEqual(7UL, repository.LastUserId);
        Assert.AreEqual(0, repository.LastOffset);
        Assert.AreEqual(20, repository.LastPageSize);
        Assert.AreEqual(cancellation.Token, repository.LastToken);
    }

    [TestMethod]
    [DataRow(1, 1, 0)]
    [DataRow(2, 20, 20)]
    [DataRow(3, 10, 20)]
    [DataRow(2, 100, 100)]
    [DataRow(int.MaxValue, 1, int.MaxValue - 1)]
    public async Task Handle_ConvertsPageToOffset(int page, int pageSize, int expectedOffset)
    {
        var repository = new DocumentRepositoryStub();
        var handler = new Handler(repository);

        var response = await handler.Handle(new Query(7, page, pageSize), default);

        Assert.IsTrue(response.Status);
        Assert.AreEqual(1, repository.CallCount);
        Assert.AreEqual(expectedOffset, repository.LastOffset);
        Assert.AreEqual(pageSize, repository.LastPageSize);
    }

    [TestMethod]
    public async Task Handle_ReturnsSuccessForEmptyResult()
    {
        var handler = new Handler(new DocumentRepositoryStub());

        var response = await handler.Handle(new Query(7), default);

        Assert.IsTrue(response.Status);
        Assert.IsNull(response.ErrorCode);
        Assert.IsNotNull(response.Data);
        Assert.AreEqual(0, response.Data.Count);
    }

    [TestMethod]
    public async Task Handle_RejectsInvalidUserWithoutCallingRepository()
    {
        var repository = new DocumentRepositoryStub();
        var handler = new Handler(repository);

        var response = await handler.Handle(new Query(0), default);

        Assert.IsFalse(response.Status);
        Assert.AreEqual("ssmf-400-1001", response.ErrorCode);
        Assert.IsNull(response.Data);
        Assert.AreEqual(0, repository.CallCount);
    }

    [TestMethod]
    [DataRow(0, 20, "ssmf-400-1002")]
    [DataRow(-1, 20, "ssmf-400-1002")]
    [DataRow(1, 0, "ssmf-400-1003")]
    [DataRow(1, -1, "ssmf-400-1003")]
    [DataRow(1, 101, "ssmf-400-1003")]
    [DataRow(int.MaxValue, 100, "ssmf-400-1004")]
    public async Task Handle_RejectsInvalidPagingWithoutCallingRepository(int page, int pageSize, string expectedCode)
    {
        var repository = new DocumentRepositoryStub();
        var handler = new Handler(repository);

        var response = await handler.Handle(new Query(7, page, pageSize), default);

        Assert.IsFalse(response.Status);
        Assert.AreEqual(expectedCode, response.ErrorCode);
        Assert.IsNull(response.Data);
        Assert.IsFalse(string.IsNullOrWhiteSpace(response.ResponseMessage));
        Assert.AreEqual(0, repository.CallCount);
    }

    [TestMethod]
    public async Task Handle_ReturnsStableErrorCodeForRepeatedFailure()
    {
        var repository = new DocumentRepositoryStub();
        var handler = new Handler(repository);

        var first = await handler.Handle(new Query(7, 0), default);
        var second = await handler.Handle(new Query(7, 0), default);

        Assert.AreEqual("ssmf-400-1002", first.ErrorCode);
        Assert.AreEqual(first.ErrorCode, second.ErrorCode);
        Assert.AreEqual(0, repository.CallCount);
    }

    [TestMethod]
    public async Task Handle_PropagatesRepositoryFailure()
    {
        var expected = new InvalidOperationException("Repository unavailable");
        var repository = new DocumentRepositoryStub { Failure = expected };
        var handler = new Handler(repository);

        var actual = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => handler.Handle(new Query(7), default));

        Assert.AreSame(expected, actual);
        Assert.AreEqual(1, repository.CallCount);
    }

    [TestMethod]
    public async Task Handle_RejectsCancellationWithoutCallingRepository()
    {
        var repository = new DocumentRepositoryStub();
        var handler = new Handler(repository);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => handler.Handle(new Query(7), cancellation.Token));

        Assert.AreEqual(0, repository.CallCount);
    }
}
