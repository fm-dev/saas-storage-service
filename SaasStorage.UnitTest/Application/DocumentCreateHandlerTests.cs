using Microsoft.VisualStudio.TestTools.UnitTesting;
using SaasStorage.Application.Responses;
using SaasStorage.Application.Service.Mutations.Document.Create;
using SaasStorage.UnitTest.TestDoubles;

namespace SaasStorage.UnitTest.Application;

[TestClass]
public sealed class DocumentCreateHandlerTests
{
    private static Command ValidRequest => new(
        7, "Invoice", "Finance", "invoice.pdf", "documents/invoice.pdf", "documents", "application/pdf", 128, "March invoice");

    [TestMethod]
    public async Task Handle_MapsMetadataAndReturnsCreatedDocument()
    {
        var request = ValidRequest;
        var expected = new DocumentResponse
        {
            Id = 42,
            UserId = 7,
            Title = "Invoice",
            Category = "Finance",
            Description = "March invoice",
            FileName = "invoice.pdf",
            MimeType = "application/pdf",
            FileSize = 128,
            CreatedAt = DateTime.UnixEpoch,
            UpdatedAt = DateTime.UnixEpoch
        };
        var repository = new DocumentRepositoryStub { CreateResult = expected };
        using var cancellation = new CancellationTokenSource();

        var response = await new Handler(repository).Handle(request, cancellation.Token);

        Assert.IsTrue(response.Status);
        Assert.AreEqual("Document created successfully.", response.ResponseMessage);
        Assert.IsNull(response.ErrorCode);
        Assert.AreSame(expected, response.Data);
        Assert.AreEqual(1, repository.CallCount);
        Assert.AreEqual(cancellation.Token, repository.LastToken);
        var document = repository.LastCreatedDocument;
        Assert.IsNotNull(document);
        Assert.AreEqual(request.UserId, document.UserId);
        Assert.AreEqual(request.Title, document.Title);
        Assert.AreEqual(request.Category, document.Category);
        Assert.AreEqual(request.Description, document.Description);
        Assert.AreEqual(request.FileName, document.FileName);
        Assert.AreEqual(request.ObjectKey, document.ObjectKey);
        Assert.AreEqual(request.BucketName, document.BucketName);
        Assert.AreEqual(request.MimeType, document.MimeType);
        Assert.AreEqual(request.FileSize, document.FileSize);
        Assert.AreEqual(0UL, document.Id);
        Assert.IsNull(document.CreatedAt);
        Assert.IsNull(document.UpdatedAt);
        Assert.IsNull(document.DeletedAt);
    }

    public static IEnumerable<object[]> InvalidRequests()
    {
        yield return [ValidRequest with { UserId = 0 }, "ssmf-400-1001", "userId must be greater than zero."];
        foreach (var value in new[] { null, "", " \t" })
        {
            yield return [ValidRequest with { Title = value! }, "ssmf-400-1005", "title is required."];
            yield return [ValidRequest with { Category = value! }, "ssmf-400-1006", "category is required."];
            yield return [ValidRequest with { FileName = value! }, "ssmf-400-1007", "fileName is required."];
            yield return [ValidRequest with { ObjectKey = value! }, "ssmf-400-1008", "objectKey is required."];
            yield return [ValidRequest with { BucketName = value! }, "ssmf-400-1009", "bucketName is required."];
            yield return [ValidRequest with { MimeType = value! }, "ssmf-400-1010", "mimeType is required."];
        }
        yield return [ValidRequest with { Title = new string('x', 151) }, "ssmf-400-1005", "title must not exceed 150 characters."];
        yield return [ValidRequest with { Category = new string('x', 51) }, "ssmf-400-1006", "category must not exceed 50 characters."];
        yield return [ValidRequest with { FileName = new string('x', 256) }, "ssmf-400-1007", "fileName must not exceed 255 characters."];
        yield return [ValidRequest with { ObjectKey = new string('x', 513) }, "ssmf-400-1008", "objectKey must not exceed 512 characters."];
        yield return [ValidRequest with { BucketName = new string('x', 64) }, "ssmf-400-1009", "bucketName must not exceed 63 characters."];
        yield return [ValidRequest with { MimeType = new string('x', 101) }, "ssmf-400-1010", "mimeType must not exceed 100 characters."];
        yield return [ValidRequest with { Description = new string('x', 65536) }, "ssmf-400-1011", "description must not exceed 65535 UTF-8 bytes."];
        yield return [ValidRequest with { Description = new string('\u20ac', 21846) }, "ssmf-400-1011", "description must not exceed 65535 UTF-8 bytes."];
    }

    [TestMethod]
    [DynamicData(nameof(InvalidRequests))]
    public async Task Handle_RejectsInvalidMetadataWithoutSaving(Command request, string errorCode, string errorMessage)
    {
        var repository = new DocumentRepositoryStub();

        var response = await new Handler(repository).Handle(request, default);

        Assert.IsFalse(response.Status);
        Assert.AreEqual(errorCode, response.ErrorCode);
        Assert.IsNull(response.Data);
        Assert.AreEqual(errorMessage, response.ResponseMessage);
        Assert.AreEqual(0, repository.CallCount);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("maximum")]
    public async Task Handle_AcceptsFieldLimitsOptionalDescriptionAndEmptyFiles(string? description)
    {
        var request = ValidRequest with
        {
            Title = new string('t', 150),
            Category = new string('c', 50),
            FileName = new string('f', 255),
            ObjectKey = new string('k', 512),
            BucketName = new string('b', 63),
            MimeType = new string('m', 100),
            Description = description is null or "" ? description : new string('\u20ac', 21845),
            FileSize = 0
        };
        var repository = new DocumentRepositoryStub
        {
            CreateResult = new DocumentResponse
            {
                Id = 1,
                UserId = 7,
                Title = request.Title,
                Category = request.Category,
                Description = request.Description,
                FileName = request.FileName,
                MimeType = request.MimeType,
                FileSize = 0
            }
        };

        var response = await new Handler(repository).Handle(request, default);

        Assert.IsTrue(response.Status);
        Assert.AreEqual(1, repository.CallCount);
    }

    [TestMethod]
    public async Task Handle_ReturnsConflictForDuplicateStorageLocation()
    {
        var repository = new DocumentRepositoryStub { CreateResult = null };

        var response = await new Handler(repository).Handle(ValidRequest, default);

        Assert.IsFalse(response.Status);
        Assert.AreEqual("ssmf-409-1012", response.ErrorCode);
        Assert.IsNull(response.Data);
        Assert.AreEqual(1, repository.CallCount);
    }

    [TestMethod]
    public async Task Handle_PropagatesRepositoryFailure()
    {
        var expected = new InvalidOperationException("Repository unavailable");
        var repository = new DocumentRepositoryStub { Failure = expected };

        var actual = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => new Handler(repository).Handle(ValidRequest, default));

        Assert.AreSame(expected, actual);
    }

    [TestMethod]
    public async Task Handle_RejectsCancellationWithoutSaving()
    {
        var repository = new DocumentRepositoryStub();

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => new Handler(repository).Handle(ValidRequest, new CancellationToken(canceled: true)));

        Assert.AreEqual(0, repository.CallCount);
    }
}
