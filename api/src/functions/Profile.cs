using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed class ProfileController(ControllerServices services, ProfileService profile) : BaseController(services)
{
	[Function(Routes.ProfileUpdate.Name)]
	[AuthRequired]
	public Task<PlayerData> Update(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.ProfileUpdate.Method, Route = Routes.ProfileUpdate.Path)]
		HttpRequestData request, [FromBody] ProfileUpdateRequest body, CancellationToken ct)
	{
		return profile.UpdateAsync(Player, body, ct);
	}

	[Function(Routes.ProfileDelete.Name)]
	[AuthRequired]
	public Task<Empty> Delete(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.ProfileDelete.Method, Route = Routes.ProfileDelete.Path)]
		HttpRequestData request, CancellationToken ct)
	{
		return profile.DeleteAsync(Player, ct);
	}

	[Function(Routes.ProfileAddMethod.Name)]
	[AuthRequired]
	public Task<ProviderAddResponse> AddMethod(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.ProfileAddMethod.Method, Route = Routes.ProfileAddMethod.Path)]
		HttpRequestData request, [FromBody] ProviderAddRequest body, CancellationToken ct)
	{
		return profile.AddMethodAsync(Player, body, ct);
	}
}
