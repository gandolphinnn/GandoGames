using Api.Common;

namespace Api.Http;

public sealed class PlayerContext
{
	public Player? Current { get; internal set; }
}
