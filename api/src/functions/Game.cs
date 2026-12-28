using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed class GameController(ControllerServices services, GameService games) : BaseController(services)
{
	[Function(Routes.GameState.Name)]
	[AuthRequired]
	public Task<IGameState?> State(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.GameState.Method, Route = Routes.GameState.Path)]
		HttpRequestData request, [FromBody] GameRequest body, CancellationToken ct)
	{
		return games.StateAsync(Player, body, ct);
	}

	[Function(Routes.GameAction.Name)]
	[AuthRequired]
	public Task<IGameState?> Action(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.GameAction.Method, Route = Routes.GameAction.Path)]
		HttpRequestData request, [FromBody] GameActionRequest body, CancellationToken ct)
	{
		return games.ActionAsync(Player, body, ct);
	}

	[Function(Routes.GameReset.Name)]
	[AuthRequired]
	public Task<IGameState> Reset(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.GameReset.Method, Route = Routes.GameReset.Path)]
		HttpRequestData request, [FromBody] GameRequest body, CancellationToken ct)
	{
		return games.ResetAsync(Player, body, ct);
	}
}
