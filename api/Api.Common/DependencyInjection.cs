using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Common;

public static class DependencyInjection
{
	public static IServiceCollection AddApiCommon(this IServiceCollection services)
	{
		services.Configure<JsonSerializerOptions>(ContractJson.Configure);
		services.AddScoped<DbContext>();
		services.AddScoped<AuthService>();
		services.AddSingleton<GameHub>();
		services.AddScoped<SignalRService>();
		services.AddScoped<IGameEvents>(provider => provider.GetRequiredService<SignalRService>());
		services.AddScoped<ProfileService>();
		services.AddScoped<FriendsService>();
		services.AddScoped<RoomService>();
		services.AddScoped<GameService>();
		services.AddSingleton<ResourceLock>();
		services.AddSingleton<PlayerObjects>();
		return services;
	}
}
