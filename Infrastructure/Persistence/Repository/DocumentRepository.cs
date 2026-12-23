using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using SaasStorage.Application.Interface;
using SaasStorage.Application.Responses;
using SaasStorage.Domain.Entitty;
using SaasStorage.Infrastructure.Persistence.Context;

namespace SaasStorage.Infrastructure.Persistence.Repository;

public sealed class DocumentRepository(AppDbContext dbContext) : IDocumentRepository
{
    public async Task<DocumentResponse?> CreateDocumentAsync(Document document, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        dbContext.Documents.Add(document);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySqlException { Number: 1062 })
        {
            dbContext.Entry(document).State = EntityState.Detached;
            return null;
        }

        return new DocumentResponse
        {
            Id = document.Id,
            UserId = document.UserId,
            Title = document.Title,
            Category = document.Category,
            Description = document.Description,
            FileName = document.FileName,
            MimeType = document.MimeType,
            FileSize = document.FileSize,
            CreatedAt = document.CreatedAt,
            UpdatedAt = document.UpdatedAt
        };
    }

    public async Task<IReadOnlyList<DocumentResponse>> GetDocumentsAsync(
        ulong userId,
        int offset,
        int pageSize,
        CancellationToken cancellationToken)
        => await dbContext.Documents
            .AsNoTracking()
            .Where(document => document.UserId == userId && document.DeletedAt == null)
            .OrderByDescending(document => document.Id)
            .Skip(offset)
            .Take(pageSize)
            .Select(document => new DocumentResponse
            {
                Id = document.Id,
                UserId = document.UserId,
                Title = document.Title,
                Category = document.Category,
                Description = document.Description,
                FileName = document.FileName,
                MimeType = document.MimeType,
                FileSize = document.FileSize,
                CreatedAt = document.CreatedAt,
                UpdatedAt = document.UpdatedAt
            })
            .ToListAsync(cancellationToken);
}
