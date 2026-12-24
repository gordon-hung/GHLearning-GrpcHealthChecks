using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using GHLearning.GrpcHealthChecksSample.GrpcService;
using GHLearning.GrpcHealthChecksSample.WebApi.Controllers;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Health.V1;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GHLearning.GrpcHealthChecksSample.WebApiTests;

/// <summary>
/// Hosts the real startup pipeline in memory. gRPC calls are answered by <see cref="GrpcServer"/>; the services that
/// would poll the health endpoint are removed and the OpenTelemetry SDK is turned off.
/// </summary>
public sealed class IsolatedAppFactory(string environment = "Development") : WebApplicationFactory<GreeterController>
{
	public GrpcServer Grpc { get; } = new();

	protected override void ConfigureWebHost(IWebHostBuilder builder)
		=> builder
			.UseEnvironment(environment)
			.UseSetting("GrpcService", "https://grpc.invalid")
			.UseSetting("OTEL_SDK_DISABLED", "true")
			.UseSetting("OtlpEndpointUrl", "http://otlp.invalid:4317/")
			.ConfigureTestServices(services =>
			{
				foreach (var descriptor in services
					.Where(x => x.ServiceType == typeof(IHostedService) && x.ImplementationType?.Assembly.GetName().Name?.StartsWith("HealthChecks.UI", StringComparison.Ordinal) == true)
					.ToArray())
				{
					services.Remove(descriptor);
				}

				services.AddHttpClient(nameof(Greeter.GreeterClient)).ConfigurePrimaryHttpMessageHandler(() => Grpc);
				services.AddHttpClient(nameof(Health.HealthClient)).ConfigurePrimaryHttpMessageHandler(() => Grpc);
			});

	/// <summary>
	/// Speaks just enough of the gRPC wire format to answer unary calls without a network.
	/// </summary>
	public sealed class GrpcServer : HttpMessageHandler
	{
		public StatusCode Status { get; set; } = StatusCode.OK;

		public ConcurrentQueue<string> Requests { get; } = new();

		// Shared between clients, so it must survive their disposal.
		protected override void Dispose(bool disposing) { }

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			var body = (await request.Content!.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false)).AsMemory(5);
			IMessage reply;
			if (request.RequestUri!.AbsolutePath == "/greet.Greeter/SayHello")
			{
				reply = new HelloReply { Message = "Hello " + HelloRequest.Parser.ParseFrom(body.Span).Name };
				Requests.Enqueue(request.RequestUri.AbsolutePath);
			}
			else
			{
				reply = new HealthCheckResponse { Status = HealthCheckResponse.Types.ServingStatus.Serving };
				Requests.Enqueue($"{request.RequestUri.AbsolutePath}?{HealthCheckRequest.Parser.ParseFrom(body.Span).Service}");
			}

			var message = reply.ToByteArray();
			var frame = new byte[message.Length + 5];
			BinaryPrimitives.WriteInt32BigEndian(frame.AsSpan(1), message.Length);
			message.CopyTo(frame, 5);
			var response = new HttpResponseMessage(HttpStatusCode.OK)
			{
				RequestMessage = request,
				Version = HttpVersion.Version20,
				Content = new ByteArrayContent(Status == StatusCode.OK ? frame : [])
			};
			response.Content.Headers.ContentType = new MediaTypeHeaderValue("application/grpc");
			response.TrailingHeaders.Add("grpc-status", ((int)Status).ToString());
			return response;
		}
	}
}
