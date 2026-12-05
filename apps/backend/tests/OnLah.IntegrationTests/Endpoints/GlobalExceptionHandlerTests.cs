using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OnLah.Api.Middleware;
using OnLah.IntegrationTests.Common;
using Xunit;

namespace OnLah.IntegrationTests.Endpoints;

public sealed class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task TryHandleAsync_AnyException_Writes500ProblemWithTheCorrelationIdAndNoExceptionDetail()
    {
        var services = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        var logger = new RecordingLogger<GlobalExceptionHandler>();
        var handler = new GlobalExceptionHandler(logger, services.GetRequiredService<IProblemDetailsService>());
        var context = new DefaultHttpContext { RequestServices = services, TraceIdentifier = "trace-1" };
        context.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(context, new InvalidOperationException("secret connection detail"), default);

        Assert.True(handled);
        Assert.Equal(500, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(500, body.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("An unexpected error occurred.", body.RootElement.GetProperty("title").GetString());
        Assert.Equal("trace-1", body.RootElement.GetProperty("correlationId").GetString());
        Assert.DoesNotContain("secret connection detail", body.RootElement.GetRawText());
        Assert.Contains(logger.Entries, e => e.Message.Contains("trace-1"));
    }

    [Fact]
    public async Task TryHandleAsync_ClientAcceptsOnlyHtml_StillWritesTheJsonProblem()
    {
        var services = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        var handler = new GlobalExceptionHandler(
            new RecordingLogger<GlobalExceptionHandler>(), services.GetRequiredService<IProblemDetailsService>());
        var context = new DefaultHttpContext { RequestServices = services, TraceIdentifier = "trace-2" };
        context.Request.Headers.Accept = "text/html";
        context.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(context, new InvalidOperationException("boom"), default);

        Assert.True(handled);
        Assert.Equal(500, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal("trace-2", body.RootElement.GetProperty("correlationId").GetString());
    }
}
