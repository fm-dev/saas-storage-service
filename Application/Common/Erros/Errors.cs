using System;
using SaasStorage.Application.Responses;

namespace SaasStorage.Application.Common.Erros;

public static class Errors
{
    // Resolver: Query.inquerydocuments.
    public static class InqueryDocuments
    {
        public static BaseResponse<IReadOnlyList<DocumentResponse>> InvalidUserId()
            => BaseResponse<IReadOnlyList<DocumentResponse>>.Error("userId must be greater than zero.", 400, 1001);

        public static BaseResponse<IReadOnlyList<DocumentResponse>> InvalidPage()
            => BaseResponse<IReadOnlyList<DocumentResponse>>.Error("page must be greater than zero.", 400, 1002);

        public static BaseResponse<IReadOnlyList<DocumentResponse>> InvalidPageSize()
            => BaseResponse<IReadOnlyList<DocumentResponse>>.Error("pageSize must be between 1 and 100.", 400, 1003);

        public static BaseResponse<IReadOnlyList<DocumentResponse>> PageOffsetTooLarge()
            => BaseResponse<IReadOnlyList<DocumentResponse>>.Error("page is too large for the requested pageSize.", 400, 1004);
    }

    // Resolver: Mutation.createdocument.
    public static class CreateDocument
    {
        public static BaseResponse<DocumentResponse> InvalidUserId()
            => BaseResponse<DocumentResponse>.Error("userId must be greater than zero.", 400, 1001);

        public static BaseResponse<DocumentResponse> TitleRequired()
            => BaseResponse<DocumentResponse>.Error("title is required.", 400, 1005);

        public static BaseResponse<DocumentResponse> TitleTooLong()
            => BaseResponse<DocumentResponse>.Error("title must not exceed 150 characters.", 400, 1005);

        public static BaseResponse<DocumentResponse> CategoryRequired()
            => BaseResponse<DocumentResponse>.Error("category is required.", 400, 1006);

        public static BaseResponse<DocumentResponse> CategoryTooLong()
            => BaseResponse<DocumentResponse>.Error("category must not exceed 50 characters.", 400, 1006);

        public static BaseResponse<DocumentResponse> FileNameRequired()
            => BaseResponse<DocumentResponse>.Error("fileName is required.", 400, 1007);

        public static BaseResponse<DocumentResponse> FileNameTooLong()
            => BaseResponse<DocumentResponse>.Error("fileName must not exceed 255 characters.", 400, 1007);

        public static BaseResponse<DocumentResponse> ObjectKeyRequired()
            => BaseResponse<DocumentResponse>.Error("objectKey is required.", 400, 1008);

        public static BaseResponse<DocumentResponse> ObjectKeyTooLong()
            => BaseResponse<DocumentResponse>.Error("objectKey must not exceed 512 characters.", 400, 1008);

        public static BaseResponse<DocumentResponse> BucketNameRequired()
            => BaseResponse<DocumentResponse>.Error("bucketName is required.", 400, 1009);

        public static BaseResponse<DocumentResponse> BucketNameTooLong()
            => BaseResponse<DocumentResponse>.Error("bucketName must not exceed 63 characters.", 400, 1009);

        public static BaseResponse<DocumentResponse> MimeTypeRequired()
            => BaseResponse<DocumentResponse>.Error("mimeType is required.", 400, 1010);

        public static BaseResponse<DocumentResponse> MimeTypeTooLong()
            => BaseResponse<DocumentResponse>.Error("mimeType must not exceed 100 characters.", 400, 1010);

        public static BaseResponse<DocumentResponse> DescriptionTooLong()
            => BaseResponse<DocumentResponse>.Error("description must not exceed 65535 UTF-8 bytes.", 400, 1011);

        public static BaseResponse<DocumentResponse> DuplicateStorageLocation()
            => BaseResponse<DocumentResponse>.Error("A document with this bucketName and objectKey already exists.", 409, 1012);
    }

    public static class Configuration
    {
        public const string TiDbConnectionNotConfigured = "Configure ConnectionStrings:TiDb before starting the API.";
        public const string TiDbConnectionIncomplete = "The TiDB connection requires a server, database, user, and password.";
    }
}
