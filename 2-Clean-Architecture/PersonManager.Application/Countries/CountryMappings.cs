using PersonManager.Application.Countries.Commands.UpdateCountries;
using PersonManager.Application.Countries.Queries.GetCountries;
using PersonManager.Domain.Entities;

namespace PersonManager.Application.Countries;

/// <summary>
/// Country ↔ DTO·Command 변환
/// </summary>
internal static class CountryMappings
{
	public static CountryDto ToDto(this Country country) => new() { Id = country.Id, Name = country.Name };

	/// <summary>
	/// 요청의 null 이 아닌 값만 Entity 메서드로 변경 (null 은 "변경하지 않음")
	/// </summary>
	public static void ApplyTo(this UpdateCountriesCommand command, Country country)
	{
		if (command.Name is not null)
			country.Rename(command.Name);
	}
}
