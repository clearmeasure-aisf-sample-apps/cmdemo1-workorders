using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

[TestFixture]
public class RequestBodySizeMiddlewareTests
{
    [Test]
    public async Task InvokeAsync_Answers413_When_BodyExceedsConfiguredCap()
    {
        var next = new NextRecorder();
        var context = new DefaultHttpContext
        {
            Request = { Method = HttpMethods.Post, Path = "/api/work-orders", ContentLength = 5000 },
            Response = { Body = new MemoryStream() }
        };

        await new RequestBodySizeMiddleware(next.Invoke)
            .InvokeAsync(context, Options.Create(new RequestBodySizeGuardOptions { MaxRequestBodyBytes = 2048 }));

        context.Response.StatusCode.ShouldBe(StatusCodes.Status413PayloadTooLarge);
        next.Calls.ShouldBe(0);
    }

    [Test]
    public async Task InvokeAsync_CallsNext_When_BodyFits()
    {
        var next = new NextRecorder();
        var context = new DefaultHttpContext { Request = { Method = HttpMethods.Post, Path = "/api/work-orders", ContentLength = 10 } };

        await new RequestBodySizeMiddleware(next.Invoke)
            .InvokeAsync(context, Options.Create(new RequestBodySizeGuardOptions()));

        next.Calls.ShouldBe(1);
    }
}
