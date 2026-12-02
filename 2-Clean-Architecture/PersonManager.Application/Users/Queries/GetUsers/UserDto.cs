using PersonManager.Application.Countries.Queries.GetCountries;
using PersonManager.Domain.Enums;

namespace PersonManager.Application.Users.Queries.GetUsers;

public record UserDto
{
	public Guid Id { get; init; }
	public string? Name { get; init; }
	public string? Email { get; init; }
	public DateTime? DateOfBirth { get; init; }
	public Gender? Gender { get; init; }
	public CountryDto? Country { get; init; }
	public string? Address { get; init; }
	public bool ReceiveNewsLetters { get; init; }
	public double? Age { get; init; }
}
