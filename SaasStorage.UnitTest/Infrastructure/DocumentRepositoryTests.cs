using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SaasStorage.Domain.Entitty;
using SaasStorage.Infrastructure.Persistence.Context;
using SaasStorage.Infrastructure.Persistence.Repository;

namespace SaasStorage.UnitTest.Infrastructure;

[TestClass]
public sealed class DocumentRepositoryTests
{
    [TestMethod]
    public async Task CreateDocument_PersistsMetadataAndReturnsGeneratedId()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new AppDbContext(options);
        var document = CreateDocument(0, 7);
        document.Description = "A new document";

        var response = await new DocumentRepository(context).CreateDocumentAsync(document, default);

        Assert.IsNotNull(response);
        Assert.IsTrue(response.Id > 0);
        await using var verification = new AppDbContext(options);
        var persisted = await verification.Documents.SingleAsync();
        Assert.AreEqual(persisted.Id, response.Id);
        Assert.AreEqual(persisted.UserId, response.UserId);
        Assert.AreEqual(persisted.Title, response.Title);
        Assert.AreEqual(persisted.Category, response.Category);
        Assert.AreEqual(persisted.Description, response.Description);
        Assert.AreEqual(persisted.FileName, response.FileName);
        Assert.AreEqual(persisted.MimeType, response.MimeType);
        Assert.AreEqual(persisted.FileSize, response.FileSize);
        Assert.AreEqual(persisted.CreatedAt, response.CreatedAt);
        Assert.AreEqual(persisted.UpdatedAt, response.UpdatedAt);
        Assert.AreEqual(document.BucketName, persisted.BucketName);
        Assert.AreEqual(document.ObjectKey, persisted.ObjectKey);
        Assert.IsNull(persisted.DeletedAt);
    }

    [TestMethod]
    public async Task CreateDocument_RejectsCancellationWithoutTrackingOrSaving()
    {
        await using var context = await CreateContextAsync();

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => new DocumentRepository(context).CreateDocumentAsync(
                CreateDocument(0, 7), new CancellationToken(canceled: true)));

        Assert.IsFalse(context.ChangeTracker.Entries().Any());
        Assert.AreEqual(4, await context.Documents.CountAsync());
    }

    [TestMethod]
    public async Task GetDocuments_FiltersOwnersAndDeletedRowsAndProjectsMetadataWithoutTracking()
    {
        await using var context = await CreateContextAsync();
        var repository = new DocumentRepository(context);

        var documents = await repository.GetDocumentsAsync(1, 0, 20, default);

        Assert.AreEqual(2, documents.Count);
        var first = documents[0];
        Assert.AreEqual(4UL, first.Id);
        Assert.AreEqual(1UL, first.UserId);
        Assert.AreEqual("Document 4", first.Title);
        Assert.AreEqual("test", first.Category);
        Assert.IsNull(first.Description);
        Assert.AreEqual("test-4.txt", first.FileName);
        Assert.AreEqual("text/plain", first.MimeType);
        Assert.AreEqual(4UL, first.FileSize);
        Assert.AreEqual<DateTime?>(DateTime.UnixEpoch, first.CreatedAt);
        Assert.IsNull(first.UpdatedAt);
        Assert.AreEqual(1UL, documents[1].Id);
        Assert.IsFalse(context.ChangeTracker.Entries().Any());
    }

    [TestMethod]
    [DataRow(1, 0, 1, 4)]
    [DataRow(1, 1, 1, 1)]
    [DataRow(1, 2, 1, 0)]
    [DataRow(99, 0, 20, 0)]
    public async Task GetDocuments_AppliesOffsetAndPageSize(int userId, int offset, int pageSize, int expectedId)
    {
        await using var context = await CreateContextAsync();
        var repository = new DocumentRepository(context);

        var documents = await repository.GetDocumentsAsync((ulong)userId, offset, pageSize, default);

        Assert.AreEqual(expectedId == 0 ? 0 : 1, documents.Count);
        if (expectedId != 0) Assert.AreEqual((ulong)expectedId, documents[0].Id);
    }

    [TestMethod]
    public async Task GetDocuments_ObservesCancellation()
    {
        await using var context = await CreateContextAsync();
        var repository = new DocumentRepository(context);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => repository.GetDocumentsAsync(1, 0, 20, cancellation.Token));
    }

    private static async Task<AppDbContext> CreateContextAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var context = new AppDbContext(options);
        context.Documents.AddRange(
            CreateDocument(1, 1),
            CreateDocument(2, 2),
            CreateDocument(3, 1, deleted: true),
            CreateDocument(4, 1));
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        return context;
    }

    private static Document CreateDocument(ulong id, ulong userId, bool deleted = false) => new()
    {
        Id = id,
        UserId = userId,
        Title = $"Document {id}",
        Category = "test",
        FileName = $"test-{id}.txt",
        ObjectKey = $"documents/{id}",
        BucketName = "test",
        MimeType = "text/plain",
        FileSize = id,
        CreatedAt = DateTime.UnixEpoch,
        DeletedAt = deleted ? DateTime.UnixEpoch : null
    };
}
