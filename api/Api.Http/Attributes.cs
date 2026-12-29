using Api.Common;

namespace Api.Http;

[AttributeUsage(AttributeTargets.Method)]
public sealed class AuthRequiredAttribute(params PlayerRole[] roles) : Attribute
{
	public bool Allows(PlayerRole role) => roles.Length == 0 || role == PlayerRole.Admin || roles.Contains(role);
}

/// <summary>Generates the Azure Function and HTTP trigger for a partial controller method.</summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class GandoFuncAttribute(string endpoint) : Attribute
{
	public string Endpoint { get; } = endpoint;
}
