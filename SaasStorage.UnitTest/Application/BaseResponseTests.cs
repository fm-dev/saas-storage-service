using Microsoft.VisualStudio.TestTools.UnitTesting;
using SaasStorage.Application.Responses;

namespace SaasStorage.UnitTest.Application;

[TestClass]
public sealed class BaseResponseTests
{
    [TestMethod]
    public void Success_PreservesPayloadAndDefaultMessage()
    {
        var payload = new object();

        var response = BaseResponse<object>.Success(payload);

        Assert.IsTrue(response.Status);
        Assert.AreEqual("Success", response.ResponseMessage);
        Assert.AreSame(payload, response.Data);
        Assert.IsNull(response.ErrorCode);
    }

    [TestMethod]
    public void Success_PreservesCustomMessage()
    {
        var response = BaseResponse<string>.Success("result", "Documents loaded");

        Assert.AreEqual("Documents loaded", response.ResponseMessage);
        Assert.AreEqual("result", response.Data);
        Assert.IsTrue(response.Status);
        Assert.IsNull(response.ErrorCode);
    }

    [TestMethod]
    public void Error_UsesDefaultCodeAndNoData()
    {
        var response = BaseResponse<string>.Error("Invalid input");

        Assert.IsFalse(response.Status);
        Assert.AreEqual("Invalid input", response.ResponseMessage);
        Assert.AreEqual("ssmf-400-1000", response.ErrorCode);
        Assert.IsNull(response.Data);
    }

    [TestMethod]
    [DataRow(400, 1001, "ssmf-400-1001")]
    [DataRow(404, 1005, "ssmf-404-1005")]
    [DataRow(500, 2001, "ssmf-500-2001")]
    public void Error_FormatsStatusAndErrorNumber(int statusCode, int errorNumber, string expectedCode)
    {
        var response = BaseResponse<string>.Error("Request failed", statusCode, errorNumber);

        Assert.IsFalse(response.Status);
        Assert.AreEqual(expectedCode, response.ErrorCode);
        Assert.AreEqual("Request failed", response.ResponseMessage);
        Assert.IsNull(response.Data);
    }
}
