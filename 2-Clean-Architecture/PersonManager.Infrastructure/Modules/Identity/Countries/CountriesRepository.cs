using Gridify;
using Gridify.EntityFramework;
using Microsoft.EntityFrameworkCore;
using PersonManager.Application.Common.Queries;
using PersonManager.Application.Modules.Identity.Countries;
using PersonManager.Domain.Modules.Identity.Countries;
using PersonManager.Infrastructure.Common.Extensions;
using PersonManager.Infrastructure.Data;

namespace PersonManager.Infrastructure.Modules.Identity.Countries;

public class CountriesRepository(AppDbContext _db, IGridifyMapper<Country> _mapper) : ICountriesRepository
{
	public void AddCountries(List<Country> countries)
	{
		_db.Countries.AddRange(countries);
	}

	public async Task<PagedResult<Country>> GetCountries(ListQuery query)
	{
		var gridifyQuery = query.ToGridifyQuery();
		gridifyQuery.EnsureValid(_mapper);

		// COUNT 쿼리 + (WHERE + ORDER BY + OFFSET/FETCH) 쿼리 실행
		var paging = await _db.Countries.AsNoTracking().GridifyAsync(gridifyQuery, _mapper);

		return paging.ToPagedResult();
	}

	/// <summary>
	/// 모든 id 가 존재하는지 COUNT 쿼리 한 번으로 확인 (ids 는 중복 없이 전달)
	/// </summary>
	public async Task<bool> ExistsCountriesByIds(List<Guid> countryIds)
	{
		return await _db.Countries.CountAsync(temp => countryIds.Contains(temp.Id)) == countryIds.Count;
	}

	public async Task<List<Country>> GetCountriesByFilter(string filter)
	{
		return await _db.Countries.ApplyBulkFiltering(filter, _mapper).ToListAsync();
	}

	public void RemoveCountries(List<Country> countries)
	{
		_db.Countries.RemoveRange(countries);
	}
}
