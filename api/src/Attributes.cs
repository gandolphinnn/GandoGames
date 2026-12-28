namespace api;

/// <summary>Exports the methods of an event interface as typed TypeScript argument tuples and handlers.</summary>
[AttributeUsage(AttributeTargets.Interface, Inherited = false)]
public sealed class TypeScriptEventsAttribute : Attribute;

/// <summary>Exports a TypeScript string enum and preserves its member names in JSON.</summary>
[AttributeUsage(AttributeTargets.Enum, Inherited = false)]
public sealed class TypeScriptEnumAttribute : Attribute;

[AttributeUsage(AttributeTargets.Method)]
public sealed class AuthRequiredAttribute(params PlayerRole[] roles) : Attribute
{
	public bool Allows(PlayerRole role) => roles.Length == 0 || role == PlayerRole.Admin || roles.Contains(role);
}