using GHLearning.GrpcHealthChecksSample.GrpcService;
using GHLearning.GrpcHealthChecksSample.GrpcService.Services;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Health.V1;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenTelemetry.Instrumentation.AspNetCore;

namespace GHLearning.GrpcHealthChecksSample.GrpcServiceTests;

public sealed class GrpcServiceTests : IDisposable
{
	/// <summary>
	/// Hosts the real startup pipeline in memory with the OpenTelemetry SDK turned off, so nothing is exported.
	/// </summary>
	private sealed class IsolatedAppFactory : WebApplicationFactory<GreeterService>
	{
		protected override void ConfigureWebHost(IWebHostBuilder builder)
			=> builder
				.UseSetting("OTEL_SDK_DISABLED", "true")
				.UseSetting("OtlpEndpointUrl", "http://otlp.invalid:4317/");
	}

	// The service project only generates server code, so the client call is described here.
	private static readonly Method<HelloRequest, HelloReply> _SayHello = new(
		MethodType.Unary,
		"greet.Greeter",
		"SayHello",
		Marshallers.Create(x => x.ToByteArray(), HelloRequest.Parser.ParseFrom),
		Marshallers.Create(x => x.ToByteArray(), HelloReply.Parser.ParseFrom));

	private readonly IsolatedAppFactory _factory = new();
	private readonly GrpcChannel _channel;

	public GrpcServiceTests()
		=> _channel = GrpcChannel.ForAddress("http://localhost", new GrpcChannelOptions { HttpHandler = _factory.Server.CreateHandler() });

	public void Dispose()
	{
		_channel.Dispose();
		_factory.Dispose();
	}

	[Fact]
	public async Task SayHello_Greets_By_Name()
	{
		var reply = await _channel.CreateCallInvoker().AsyncUnaryCall(_SayHello, null, new CallOptions(), new HelloRequest { Name = "Gordon" });

		Assert.Equal("Hello Gordon", reply.Message);
	}

	[Theory]
	[InlineData("")]
	[InlineData("greet.Greeter")]
	public async Task Health_Check_Reports_Serving(string service)
	{
		var response = await new Health.HealthClient(_channel).CheckAsync(new HealthCheckRequest { Service = service });

		Assert.Equal(HealthCheckResponse.Types.ServingStatus.Serving, response.Status);
	}

	[Fact]
	public async Task Health_Check_Of_Unknown_Service_Is_Not_Found()
	{
		var exception = await Assert.ThrowsAsync<RpcException>(async () => await new Health.HealthClient(_channel).CheckAsync(new HealthCheckRequest { Service = "unknown" }));

		Assert.Equal(StatusCode.NotFound, exception.StatusCode);
	}

	[Fact]
	public async Task Root_Explains_That_A_Grpc_Client_Is_Needed()
	{
		using var client = _factory.CreateClient();

		Assert.Contains("gRPC client", await client.GetStringAsync("/"));
	}

	[Theory]
	[InlineData("/greet.Greeter/SayHello", true)]
	[InlineData("/live", false)]
	[InlineData("/metrics", false)]
	[InlineData("/app.js", false)]
	public void Only_Business_Requests_Are_Traced(string path, bool expected)
	{
		var options = _factory.Services.GetRequiredService<IOptionsMonitor<AspNetCoreTraceInstrumentationOptions>>().CurrentValue;
		var context = new DefaultHttpContext();
		context.Request.Path = path;

		Assert.Equal(expected, options.Filter!(context));
	}
}
