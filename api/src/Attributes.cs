namespace api;

/// <summary>Exports the methods of an event interface as typed TypeScript argument tuples and handlers.</summary>
[AttributeUsage(AttributeTargets.Interface, Inherited = false)]
public sealed class TypeScriptEventsAttribute : Attribute;

[AttributeUsage(AttributeTargets.Method)]
public sealed class AuthRequiredAttribute(params PlayerRole[] roles) : Attribute
{
	public bool Allows(PlayerRole role) => roles.Length == 0 || role == PlayerRole.Admin || roles.Contains(role);
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class PublicEndpointAttribute : Attribute;