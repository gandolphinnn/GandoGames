using PlayFab;

namespace GandoGames.Api.Tests;

internal sealed class FakeTransport : ITransportPlugin
{
	public List<object> Requests { get; } = [];
	public string Profile { get; set; } = "{}";
	public bool NewAccount { get; set; }
	public PlayFabErrorCode? Error { get; set; }

	public Task<object> DoPost(string fullPath, object request, Dictionary<string, string> headers)
	{
		Requests.Add(request);
		if (Error is PlayFabErrorCode error)
		{
			Error = null;
			return Task.FromResult<object>(new PlayFabError { Error = error, HttpCode = 400 });
		}
		string data = request switch
		{
			PlayFab.ServerModels.GetTitleDataRequest => """{"Data":{"guest_player_ids":"[\"old\"]"}}""",
			PlayFab.AdminModels.UpdateUserTitleDisplayNameRequest or PlayFab.ServerModels.SetTitleDataRequest => "{}",
			_ => $$$"""
				{"PlayFabId":"ABC","SessionTicket":"ticket","EntityToken":{"Entity":{"Id":"entity"}},
				"NewlyCreated":{{{NewAccount.ToString().ToLowerInvariant()}}},"InfoResultPayload":{{{Profile}}} }
				"""
		};
		return Task.FromResult<object>("{\"code\":200,\"status\":\"OK\",\"data\":" + data + "}");
	}
}
