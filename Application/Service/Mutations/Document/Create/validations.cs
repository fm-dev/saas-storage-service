using System;
using System.Text;
using SaasStorage.Application.Common.Erros;
using SaasStorage.Application.Responses;

namespace SaasStorage.Application.Service.Mutations.Document.Create;

internal static class Validations
{
    public static BaseResponse<DocumentResponse>? Validate(Command request)
    {
        if (request.UserId == 0)
            return Errors.CreateDocument.InvalidUserId();
        if (string.IsNullOrWhiteSpace(request.Title))
            return Errors.CreateDocument.TitleRequired();
        if (request.Title.Length > 150)
            return Errors.CreateDocument.TitleTooLong();
        if (string.IsNullOrWhiteSpace(request.Category))
            return Errors.CreateDocument.CategoryRequired();
        if (request.Category.Length > 50)
            return Errors.CreateDocument.CategoryTooLong();
        if (string.IsNullOrWhiteSpace(request.FileName))
            return Errors.CreateDocument.FileNameRequired();
        if (request.FileName.Length > 255)
            return Errors.CreateDocument.FileNameTooLong();
        if (string.IsNullOrWhiteSpace(request.ObjectKey))
            return Errors.CreateDocument.ObjectKeyRequired();
        if (request.ObjectKey.Length > 512)
            return Errors.CreateDocument.ObjectKeyTooLong();
        if (string.IsNullOrWhiteSpace(request.BucketName))
            return Errors.CreateDocument.BucketNameRequired();
        if (request.BucketName.Length > 63)
            return Errors.CreateDocument.BucketNameTooLong();
        if (string.IsNullOrWhiteSpace(request.MimeType))
            return Errors.CreateDocument.MimeTypeRequired();
        if (request.MimeType.Length > 100)
            return Errors.CreateDocument.MimeTypeTooLong();
        if (request.Description is not null && Encoding.UTF8.GetByteCount(request.Description) > 65535)
            return Errors.CreateDocument.DescriptionTooLong();

        return null;
    }
}
