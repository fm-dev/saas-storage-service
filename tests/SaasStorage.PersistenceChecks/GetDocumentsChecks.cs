using Microsoft.EntityFrameworkCore;
using SaasStorage.Domain.Entitty;
using SaasStorage.Infrastructure.Persistence.Context;
using SaasStorage.Infrastructure.Persistence.Repository;
using SaasStorage.Application.Service.Query.Document.List;

internal static class GetDocumentsChecks
{
    public static async Task RunAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new AppDbContext(options);
        context.Documents.AddRange(
            CreateDocument(1, 1),
            CreateDocument(2, 2),
            CreateDocument(3, 1, deleted: true),
            CreateDocument(4, 1));
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var defaultQuery = new Query(1);
        if (defaultQuery.Page != 1 || defaultQuery.PageSize != 20)
            throw new Exception("Document request defaults must be defined in the Application query.");

        var handler = new Handler(new DocumentRepository(context));
        var response = await handler.Handle(new Query(1, 1, 100), default);
        if (!response.Status || response.ResponseMessage != "Success" || response.ErrorCode is not null)
            throw new Exception("Document results must use the successful base response.");
        var documents = response.Data ?? throw new Exception("A successful documents response must contain data.");
        if (!documents.Select(document => document.Id).SequenceEqual(new ulong[] { 4, 1 })
            || documents.Any(document => document.UserId != 1))
            throw new Exception("Documents must exclude other owners and deleted records, ordered by descending ID.");
        if (documents[0].Title != "Document 4" || documents[0].Description is not null
            || documents[0].FileSize != 1 || documents[0].MimeType != "text/plain")
            throw new Exception("Document response projection failed.");

        var firstPage = (await handler.Handle(new Query(1, 1, 1), default)).Data
            ?? throw new Exception("The first page must contain data.");
        if (firstPage.Count != 1 || firstPage[0].Id != 4)
            throw new Exception("Page numbering must start at 1.");

        var page = (await handler.Handle(new Query(1, 2, 1), default)).Data
            ?? throw new Exception("A successful page must contain data.");
        if (page.Count != 1 || page[0].Id != 1)
            throw new Exception("Document pagination failed.");
        var beyondLastPage = await handler.Handle(new Query(1, 3, 1), default);
        if (!beyondLastPage.Status || beyondLastPage.Data is null || beyondLastPage.Data.Count != 0)
            throw new Exception("A page after the last result must return a successful empty list.");
        var emptyResponse = await handler.Handle(new Query(99), default);
        if (!emptyResponse.Status || emptyResponse.ResponseMessage != "Success"
            || emptyResponse.Data is null || emptyResponse.Data.Count != 0)
            throw new Exception("An owner without documents must receive an empty list.");
        if (context.ChangeTracker.Entries().Any())
            throw new Exception("Document queries must not track entities.");

        foreach (var (invalid, expectedErrorCode) in new[]
        {
            (new Query(0), "ssmf-400-1001"),
            (new Query(1, 0, 20), "ssmf-400-1002"),
            (new Query(1, -1, 20), "ssmf-400-1002"),
            (new Query(1, 1, 0), "ssmf-400-1003"),
            (new Query(1, 1, 101), "ssmf-400-1003"),
            (new Query(1, int.MaxValue, 100), "ssmf-400-1004")
        })
        {
            var error = await handler.Handle(invalid, default);
            if (error.Status || error.Data is not null || string.IsNullOrWhiteSpace(error.ResponseMessage)
                || error.ErrorCode != expectedErrorCode)
                throw new Exception("Invalid document input must return an error base response.");
        }

        try
        {
            await handler.Handle(new Query(1), new CancellationToken(canceled: true));
            throw new Exception("The documents query ignored cancellation.");
        }
        catch (OperationCanceledException) { }

        Console.WriteLine("Passed: documents owner/deletion filters, ordering, paging, projection, validation, and cancellation (in-memory only).");
    }

    private static Document CreateDocument(ulong id, ulong userId, bool deleted = false) => new()
    {
        Id = id,
        UserId = userId,
        Title = $"Document {id}",
        Category = "test",
        FileName = "test.txt",
        ObjectKey = $"documents/{id}",
        BucketName = "test",
        MimeType = "text/plain",
        FileSize = 1,
        DeletedAt = deleted ? DateTime.UtcNow : null
    };
}
