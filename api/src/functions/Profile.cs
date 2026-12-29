using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed partial class ProfileController(ControllerServices services, ProfileService profile) : BaseController(services)
{
	[GandoFunc(nameof(Endpoints.ProfileUpdate))]
	[AuthRequired]
	public partial Task<PlayerData> Update(HttpRequestData request, [FromBody] ProfileUpdateRequest body, CancellationToken ct)
	{
		return profile.UpdateAsync(Player, body, ct);
	}

	[GandoFunc(nameof(Endpoints.ProfileDelete))]
	[AuthRequired]
	public partial Task<Empty> Delete(HttpRequestData request, CancellationToken ct)
	{
		return profile.DeleteAsync(Player, ct);
	}

	[GandoFunc(nameof(Endpoints.ProfileAddMethod))]
	[AuthRequired]
	public partial Task<ProviderAddResponse> AddMethod(HttpRequestData request, [FromBody] ProviderAddRequest body, CancellationToken ct)
	{
		return profile.AddMethodAsync(Player, body, ct);
	}
}
