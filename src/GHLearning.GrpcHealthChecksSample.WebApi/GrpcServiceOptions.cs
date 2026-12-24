namespace GHLearning.GrpcHealthChecksSample.WebApi;

public record GrpcServiceOptions
{
	public Uri BaseUrl { get; set; } = default!;
}
