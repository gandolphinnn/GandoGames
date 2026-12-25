using System.Text.Json;
using api;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using IHost host = new HostBuilder()
	.ConfigureFunctionsWorkerDefaults()
	.ConfigureServices(services =>
	{
		services.Configure<JsonSerializerOptions>(ContractJson.Configure);
		services.AddScoped<DbContext>();
		services.AddScoped<AuthService>();
		services.AddScoped<PlayerContext>();
		services.AddSingleton<GameHub>();
		services.AddScoped<SignalRService>();
		services.AddScoped<ControllerServices>();
	}).Build();

host.Run();
