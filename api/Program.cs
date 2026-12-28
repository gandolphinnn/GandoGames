using System.Text.Json;
using api;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using IHost host = new HostBuilder()
	.ConfigureFunctionsWorkerDefaults((context, worker) =>
	{
		HashSet<string> allowedOrigins = new(StringComparer.Ordinal)
		{
			"https://www.gandogames.org"
		};
		if (context.HostingEnvironment.IsDevelopment())
		{
			allowedOrigins.Add("http://localhost:1212");
			allowedOrigins.Add("http://127.0.0.1:1212");
		}

		worker.Use(next => async invocation =>
		{
			await next(invocation);
			HttpResponseData? response = invocation.GetHttpResponseData();
			if (response == null) return;

			response.Headers.Add("Vary", "Origin");
			HttpRequestData? request = await invocation.GetHttpRequestDataAsync();
			if (request == null || !request.Headers.TryGetValues("Origin", out IEnumerable<string>? origins)
				|| origins.ToArray() is not [string origin] || !allowedOrigins.Contains(origin)) return;

			response.Headers.Add("Access-Control-Allow-Origin", origin);
			if (request.Method == "OPTIONS")
			{
				response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, PUT, PATCH, DELETE, QUERY");
				response.Headers.Add("Access-Control-Allow-Headers", "Authorization, Content-Type");
			}
		});
		worker.UseMiddleware<HttpMiddleware>();
	})
	.ConfigureServices(services =>
	{
		services.Configure<JsonSerializerOptions>(ContractJson.Configure);
		services.AddScoped<DbContext>();
		services.AddScoped<AuthService>();
		services.AddScoped<PlayerContext>();
		services.AddSingleton<GameHub>();
		services.AddScoped<SignalRService>();
		services.AddScoped<IGameEvents>(provider => provider.GetRequiredService<SignalRService>());
		services.AddScoped<ControllerServices>();
		services.AddScoped<ProfileService>();
		services.AddScoped<FriendsService>();
		services.AddScoped<RoomService>();
		services.AddScoped<GameService>();
		services.AddSingleton<ResourceLock>();
		services.AddSingleton<PlayerObjects>();
	}).Build();

host.Run();
