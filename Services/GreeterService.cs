using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using System.Diagnostics;

namespace GrpcOtelDemo;

public class GreeterService : Greeter.GreeterBase
{
    private readonly ILogger<GreeterService> _logger;

    public GreeterService(ILogger<GreeterService> logger)
    {
        _logger = logger;
    }

    public override Task<HelloReply> SayHello(Empty request, ServerCallContext context)
    {
        _logger.LogInformation("SayHello called");
        return Task.FromResult(new HelloReply { Message = "Hello World" });
    }
}
