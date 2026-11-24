using PersonManager.Application.Common.Queries;
using PersonManager.Domain.Modules.Identity.Countries;

namespace PersonManager.Application.Modules.Identity.Countries;

public interface ICountriesRepository
{
	/// <summary>
	/// 추가 대상으로 표시 (IUnitOfWork.SaveChanges 에서 INSERT)
	/// </summary>
	void AddCountries(List<Country> countries);

	Task<PagedResult<Country>> GetCountries(ListQuery query);

	Task<bool> ExistsCountriesByIds(List<Guid> countryIds);

	/// <summary>
	/// filter 에 맞는 Country 를 모두 조회 (반환된 Entity 를 바꾸거나 Remove 하면 IUnitOfWork.SaveChanges 에서 저장)
	/// </summary>
	Task<List<Country>> GetCountriesByFilter(string filter);

	/// <summary>
	/// 삭제 대상으로 표시 (IUnitOfWork.SaveChanges 에서 DELETE)
	/// </summary>
	void RemoveCountries(List<Country> countries);
}
