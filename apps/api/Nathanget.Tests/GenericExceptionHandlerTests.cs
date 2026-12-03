using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Nathanget.Api.Http;

namespace Nathanget.Tests;

public class GenericExceptionHandlerTests
{
    [Fact]
    public async Task Svarar_500_med_generiskt_meddelande_och_läcker_inte_undantaget()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var handler = new GenericExceptionHandler(NullLogger<GenericExceptionHandler>.Instance);

        var handled = await handler.TryHandleAsync(
            context,
            new InvalidOperationException("relation \"user\" does not exist"),
            TestContext.Current.CancellationToken);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        var text = await new StreamReader(context.Response.Body).ReadToEndAsync(TestContext.Current.CancellationToken);
        var body = JsonSerializer.Deserialize<ErrorResponse>(text, JsonSerializerOptions.Web);
        Assert.Equal("Något gick fel", body?.Error);
        Assert.DoesNotContain("relation", text);
    }
}
