using System.Net;
using System.Text.Json;
using System.Reflection;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenTelemetry.Instrumentation.AspNetCore;

namespace GHLearning.GrpcHealthChecksSample.WebApiTests;

public sealed class WebApiTests : IDisposable
{
	private readonly IsolatedAppFactory _factory = new();
	private readonly HttpClient _client;

	public WebApiTests() => _client = _factory.CreateClient();

	public void Dispose()
	{
		_client.Dispose();
		_factory.Dispose();
	}

	[Fact]
	public async Task SayHello_Returns_Reply_Of_Grpc_Service()
	{
		var reply = await _client.GetStringAsync("/api/greeter/sayhello?name=Gordon");

		Assert.Equal("Hello Gordon", reply.Trim('"'));
	}

	[Theory]
	[InlineData("/api/health/check", "")]
	[InlineData("/api/health/check/greet-greeter", "greet.Greeter")]
	public async Task Health_Check_Asks_For_Matching_Service(string path, string service)
	{
		var status = await _client.GetStringAsync(path);

		Assert.Equal("\"Serving\"", status);
		Assert.Equal($"/grpc.health.v1.Health/Check?{service}", Assert.Single(_factory.Grpc.Requests));
	}

	[Fact]
	public async Task Grpc_Failure_Becomes_Server_Error()
	{
		_factory.Grpc.Status = StatusCode.Internal;

		using var response = await _client.GetAsync("/api/greeter/sayhello?name=Gordon");

		Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
		Assert.Contains("Custom error", await response.Content.ReadAsStringAsync());
	}

	[Fact]
	public async Task Healthz_Lists_Every_Check()
	{
		using var json = JsonDocument.Parse(await _client.GetStringAsync("/healthz"));

		Assert.Equal("Healthy", json.RootElement.GetProperty("Status").GetString());
		Assert.Equal("Healthy", json.RootElement.GetProperty("Entries").GetProperty("self").GetProperty("Status").GetString());
	}

	/// <summary>
	/// The dashboard loads these only when it polls, so a missing one leaves it empty without failing the page.
	/// </summary>
	[Fact]
	public void Health_Ui_Dependencies_Are_Deployed()
	{
		var references = typeof(global::HealthChecks.UI.Configuration.Settings).Assembly.GetReferencedAssemblies();

		Assert.All(references, x => Assert.NotNull(Assembly.Load(x)));
	}

	[Theory]
	[InlineData("/live")]
	[InlineData("/healthz-ui")]
	[InlineData("/api/info")]
	[InlineData("/openapi/v1.json")]
	public async Task Endpoint_Responds(string path)
	{
		using var response = await _client.GetAsync(path);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	[Fact]
	public async Task OpenApi_Is_Hidden_Outside_Development()
	{
		using var factory = new IsolatedAppFactory("Production");
		using var client = factory.CreateClient();

		using var response = await client.GetAsync("/openapi/v1.json");

		Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
	}

	[Theory]
	[InlineData("/api/greeter/sayhello", true)]
	[InlineData("/live", false)]
	[InlineData("/healthz", false)]
	[InlineData("/app.js", false)]
	public void Only_Business_Requests_Are_Traced(string path, bool expected)
	{
		var options = _factory.Services.GetRequiredService<IOptionsMonitor<AspNetCoreTraceInstrumentationOptions>>().CurrentValue;
		var context = new DefaultHttpContext();
		context.Request.Path = path;

		Assert.Equal(expected, options.Filter!(context));
	}
}
