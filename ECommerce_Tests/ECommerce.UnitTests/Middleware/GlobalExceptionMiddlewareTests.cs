using System.Text.Json;
using ECommerce.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace ECommerce.UnitTests.Middleware;

public class GlobalExceptionMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WhenUnhandledExceptionOccurs_Returns500JsonAndLogsError()
    {
        var loggerMock = new Mock<ILogger<GlobalExceptionMiddleware>>();
        var middleware = new GlobalExceptionMiddleware(
            _ => throw new Exception("Sensitive internal error"),
            loggerMock.Object);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        context.Request.Method = "GET";
        context.Request.Path = "/api/test";

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal("application/json", context.Response.ContentType);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var json = await new StreamReader(context.Response.Body).ReadToEndAsync();
        using var doc = JsonDocument.Parse(json);

        Assert.Equal(500, doc.RootElement.GetProperty("statusCode").GetInt32());
        Assert.Equal(
            "An unexpected error occurred. Please try again later.",
            doc.RootElement.GetProperty("message").GetString());
        Assert.False(string.IsNullOrWhiteSpace(doc.RootElement.GetProperty("traceId").GetString()));
    }

    [Theory]
    [InlineData(typeof(ArgumentException), 400)]
    [InlineData(typeof(InvalidOperationException), 400)]
    [InlineData(typeof(KeyNotFoundException), 404)]
    [InlineData(typeof(UnauthorizedAccessException), 403)]
    public async Task InvokeAsync_MapsDomainExceptionsToExpectedStatusCodes(
        Type exceptionType,
        int expectedStatusCode)
    {
        var loggerMock = new Mock<ILogger<GlobalExceptionMiddleware>>();
        var exception = (Exception)Activator.CreateInstance(exceptionType, "Domain error message")!;
        var middleware = new GlobalExceptionMiddleware(
            _ => throw exception,
            loggerMock.Object);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedStatusCode, context.Response.StatusCode);
    }
}
