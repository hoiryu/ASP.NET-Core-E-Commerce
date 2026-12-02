namespace PersonManager.Application.Countries.Queries.GetCountries;

public record CountryDto
{
	public Guid Id { get; init; }
	public string? Name { get; init; }
}
