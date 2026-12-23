using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaasStorage.Domain.Entitty;

namespace SaasStorage.Infrastructure.Persistence.Configurations;

public sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("documents");

        builder.HasKey(document => document.Id);
        builder.Property(document => document.Id)
            .HasColumnName("id").HasColumnType("bigint unsigned").ValueGeneratedOnAdd();
        builder.Property(document => document.UserId)
            .HasColumnName("user_id").HasColumnType("bigint unsigned");
        builder.Property(document => document.Title)
            .HasColumnName("title").HasMaxLength(150).IsRequired();
        builder.Property(document => document.Category)
            .HasColumnName("category").HasMaxLength(50).IsRequired();
        builder.Property(document => document.Description)
            .HasColumnName("description").HasColumnType("text");
        builder.Property(document => document.FileName)
            .HasColumnName("file_name").HasMaxLength(255).IsRequired();
        builder.Property(document => document.ObjectKey)
            .HasColumnName("object_key").HasMaxLength(512).IsRequired();
        builder.Property(document => document.BucketName)
            .HasColumnName("bucket_name").HasMaxLength(63).IsRequired();
        builder.Property(document => document.MimeType)
            .HasColumnName("mime_type").HasMaxLength(100).IsRequired();
        builder.Property(document => document.FileSize)
            .HasColumnName("file_size").HasColumnType("bigint unsigned");
        builder.Property(document => document.CreatedAt)
            .HasColumnName("created_at").HasColumnType("datetime")
            .HasDefaultValueSql("CURRENT_TIMESTAMP").ValueGeneratedOnAdd();

        var updatedAt = builder.Property(document => document.UpdatedAt)
            .HasColumnName("updated_at").HasColumnType("datetime")
            .HasDefaultValueSql("CURRENT_TIMESTAMP").ValueGeneratedOnAddOrUpdate();
        updatedAt.Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
        updatedAt.Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);

        builder.Property(document => document.DeletedAt)
            .HasColumnName("deleted_at").HasColumnType("datetime");

        builder.HasIndex(document => document.UserId).HasDatabaseName("idx_user_id");
        builder.HasIndex(document => document.Category).HasDatabaseName("idx_category");
        builder.HasIndex(document => document.DeletedAt).HasDatabaseName("idx_deleted_at");
        builder.HasIndex(document => new { document.BucketName, document.ObjectKey })
            .IsUnique().HasDatabaseName("uk_storage");
    }
}
