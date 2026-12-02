using ClearMeasure.Bootcamp.Core.FeatureFlags;
using Grpc.Core;
using Grpc.Core.Interceptors;

namespace ClearMeasure.Bootcamp.UI.Server.Grpc;

/// <summary>
/// Rejects unary gRPC requests with <see cref="StatusCode.PermissionDenied"/> when <see cref="FeatureFlagNames.GrpcApi"/> is disabled.
/// </summary>
public sealed class GrpcFeatureFlagInterceptor(IFeatureFlagEvaluator evaluator) : Interceptor
{
    /// <inheritdoc />
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        if (!await evaluator.IsEnabledAsync(FeatureFlagNames.GrpcApi, context.CancellationToken))
        {
            throw new RpcException(new Status(
                StatusCode.PermissionDenied,
                $"The {FeatureFlagNames.GrpcApi} feature is disabled, so gRPC calls cannot run."));
        }

        return await continuation(request, context);
    }
}
