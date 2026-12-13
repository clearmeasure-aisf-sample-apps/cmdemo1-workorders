using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Api.Controllers;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Api;

[TestFixture]
public class UnassignedCountControllerTests
{
    [Test]
    public async Task Get_WhenCalled_ShouldReturnCountFromUnassignedCountQuery()
    {
        var bus = new StubBus(count: 5);
        var controller = new UnassignedCountController(bus);

        var result = await controller.Get();

        var ok = result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBe(new UnassignedCountController.UnassignedCountResponse(5));
        bus.Requests.ShouldHaveSingleItem().ShouldBeOfType<UnassignedCountQuery>();
    }

    private sealed class StubBus(int count) : IBus
    {
        public List<object> Requests { get; } = [];

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            Requests.Add(request);
            return Task.FromResult((TResponse)(object)new UnassignedCountResponse(count));
        }

        public Task<object?> Send(object request) => throw new NotSupportedException();

        public Task Publish(INotification notification) => Task.CompletedTask;
    }
}