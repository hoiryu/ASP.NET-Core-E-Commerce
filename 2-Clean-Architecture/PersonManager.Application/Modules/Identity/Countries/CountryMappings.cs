using PersonManager.Application.Modules.Identity.Countries.Dtos;
using PersonManager.Domain.Modules.Identity.Countries;

namespace PersonManager.Application.Modules.Identity.Countries;

/// <summary>
/// Country 관련 DTO ↔ Entity 변환
/// </summary>
internal static class CountryMappings
{
	public static Country ToEntity(this CountryCreateRequest request) => Country.Create(request.Name);

	/// <summary>
	/// 요청의 null 이 아닌 값만 Entity 메서드로 변경 (null 은 "변경하지 않음")
	/// </summary>
	public static void ApplyTo(this CountryUpdateRequest request, Country country)
	{
		if (request.Name is not null)
			country.Rename(request.Name);
	}

	public static CountryResponse ToResponse(this Country country) => new() { Id = country.Id, Name = country.Name };
}
