using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed partial class GameController(ControllerServices services, GameService games) : BaseController(services)
{
	[GandoFunc(nameof(Endpoints.GameState))]
	[AuthRequired]
	public partial Task<IGameState?> State(HttpRequestData request, [FromBody] GameRequest body, CancellationToken ct)
	{
		return games.StateAsync(Player, body, ct);
	}

	[GandoFunc(nameof(Endpoints.GameAction))]
	[AuthRequired]
	public partial Task<IGameState?> Action(HttpRequestData request, [FromBody] GameActionRequest body, CancellationToken ct)
	{
		return games.ActionAsync(Player, body, ct);
	}

	[GandoFunc(nameof(Endpoints.GameReset))]
	[AuthRequired]
	public partial Task<IGameState> Reset(HttpRequestData request, [FromBody] GameRequest body, CancellationToken ct)
	{
		return games.ResetAsync(Player, body, ct);
	}
}
