using Api.Common;
using Microsoft.Extensions.Logging;

namespace Api.Http;

public sealed class ControllerServices(AuthService auth, PlayerContext context, SignalRService signalR, ILoggerFactory logs)
{
	public AuthService Auth => auth;
	public PlayerContext Context => context;
	public SignalRService SignalR => signalR;
	public ILoggerFactory Logs => logs;
}

public abstract class BaseController(ControllerServices services)
{
	protected Player Player => services.Context.Current ?? throw new ApiException(ErrorCode.Unauthorized);
	protected AuthService Auth => services.Auth;
	protected SignalRService SignalR => services.SignalR;
	protected ILogger Log => services.Logs.CreateLogger(GetType());
}
