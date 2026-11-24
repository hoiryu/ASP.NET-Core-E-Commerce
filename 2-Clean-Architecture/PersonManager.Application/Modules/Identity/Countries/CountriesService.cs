using PersonManager.Application.Common.Helpers;
using PersonManager.Application.Common.Interfaces;
using PersonManager.Application.Common.Logging;
using PersonManager.Application.Common.Queries;
using PersonManager.Application.Modules.Identity.Countries.Dtos;
using PersonManager.Domain.Modules.Identity.Countries;

namespace PersonManager.Application.Modules.Identity.Countries;

public class CountriesService(ICountriesRepository _countriesRepository, IUnitOfWork _unitOfWork) : ICountriesService
{
	[LogExecutionTime(nameof(countryCreateRequests))]
	public async Task<List<CountryResponse>> CreateCountries(List<CountryCreateRequest> countryCreateRequests)
	{
		// 저장 전에 전체를 검증 (하나라도 실패하면 아무것도 저장하지 않음)
		ValidationHelper.ModelValidation(countryCreateRequests);

		// 이름 중복(요청 안, DB 에 이미 있는 값)은 유니크 인덱스가 막아 전체 롤백 (ConflictException → 409)
		List<Country> countries = [.. countryCreateRequests.Select(temp => temp.ToEntity())];
		_countriesRepository.AddCountries(countries);
		await _unitOfWork.SaveChanges();

		return [.. countries.Select(country => country.ToResponse())];
	}

	[LogExecutionTime(nameof(query))]
	public async Task<PagedResult<CountryResponse>> GetCountries(ListQuery query)
	{
		PagedResult<Country> countries = await _countriesRepository.GetCountries(query);

		return new PagedResult<CountryResponse>(
			countries.Count,
			countries.Data.Select(country => country.ToResponse())
		);
	}

	[LogExecutionTime(nameof(filter))]
	public async Task<int> UpdateCountries(string? filter, CountryUpdateRequest countryUpdateRequest)
	{
		ValidationHelper.FilterValidation(filter);

		ValidationHelper.ModelValidation(countryUpdateRequest);

		// 대상을 읽어 Entity 메서드로 변경 → SaveChanges 한 번 (트랜잭션 하나라서 하나라도 실패하면 전체 롤백)
		List<Country> countries = await _countriesRepository.GetCountriesByFilter(filter);

		foreach (Country country in countries)
			countryUpdateRequest.ApplyTo(country);

		// 이름을 여러 행에 같은 값으로 바꾸거나 이미 있는 값이면 유니크 인덱스 위반 (ConflictException → 409)
		await _unitOfWork.SaveChanges();

		return countries.Count;
	}

	[LogExecutionTime(nameof(filter))]
	public async Task<int> DeleteCountries(string? filter)
	{
		ValidationHelper.FilterValidation(filter);

		// 대상을 읽어 삭제 표시 → SaveChanges 한 번 (삭제 규칙이 생기면 Remove 전에 Entity 메서드로 검사)
		// 참조하는 User 의 CountryId 는 DB FK(ON DELETE SET NULL) 가 null 로 변경
		List<Country> countries = await _countriesRepository.GetCountriesByFilter(filter);

		_countriesRepository.RemoveCountries(countries);
		await _unitOfWork.SaveChanges();

		return countries.Count;
	}
}
