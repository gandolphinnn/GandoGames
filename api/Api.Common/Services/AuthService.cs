namespace Api.Common;

public sealed class AuthService(PlayFabDbContext db)
{
	public Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
	{
		return db.LoginAsync(request, ct);
	}

	public static void ValidateCredentials(RegisterRequest request)
	{
		if (request.Username is not { Length: >= Limits.USERNAME_MIN_LENGTH and <= Limits.USERNAME_MAX_LENGTH }
			|| request.Username.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('_' or '-')))
			throw new ApiException(ErrorCode.InvalidName);
		if (string.IsNullOrWhiteSpace(request.Email))
			throw new ApiException(ErrorCode.InvalidEmail);
		if (request.Password is not { Length: >= Limits.PASSWORD_MIN_LENGTH })
			throw new ApiException(ErrorCode.PasswordTooShort);
		if (request.Password.Length > Limits.PASSWORD_MAX_LENGTH)
			throw new ApiException(ErrorCode.InvalidData);
	}

	public Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
	{
		ValidateCredentials(request);
		return db.RegisterAsync(request, ct);
	}

	public Task<AuthResponse> GuestLoginAsync(GuestLoginRequest request, CancellationToken ct)
	{
		return db.GuestLoginAsync(request, ct);
	}

	public Task<AuthResponse> ProviderLoginAsync(ProviderLoginRequest request, CancellationToken ct)
	{
		return db.ProviderLoginAsync(request, ct);
	}

	public Task<Player?> AuthenticateAsync(string ticket, CancellationToken ct)
	{
		return db.AuthenticateAsync(ticket, ct);
	}
}