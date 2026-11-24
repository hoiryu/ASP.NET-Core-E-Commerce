using Gridify;
using Gridify.EntityFramework;
using Microsoft.EntityFrameworkCore;
using PersonManager.Application.Common.Queries;
using PersonManager.Application.Modules.Identity.Users;
using PersonManager.Domain.Modules.Identity.Users;
using PersonManager.Infrastructure.Common.Extensions;
using PersonManager.Infrastructure.Data;

namespace PersonManager.Infrastructure.Modules.Identity.Users;

public class UsersRepository(AppDbContext _db, IGridifyMapper<User> _mapper) : IUsersRepository
{
	public void AddUsers(List<User> users)
	{
		_db.Users.AddRange(users);
	}

	/// <summary>
	/// 추적 중인 users 의 Country 를 쿼리 한 번으로 로드 (EF Core 가 내비게이션 속성에 자동 연결)
	/// </summary>
	public async Task LoadCountries(List<User> users)
	{
		List<Guid> countryIds = [.. users.Select(temp => temp.CountryId).OfType<Guid>().Distinct()];
		if (countryIds.Count > 0)
			await _db.Countries.Where(temp => countryIds.Contains(temp.Id)).LoadAsync();
	}

	public async Task<PagedResult<User>> GetUsers(ListQuery query)
	{
		var gridifyQuery = query.ToGridifyQuery();
		gridifyQuery.EnsureValid(_mapper);

		// COUNT 쿼리 + (JOIN + WHERE + ORDER BY + OFFSET/FETCH) 쿼리 실행
		var paging = await _db.Users.AsNoTracking().Include(temp => temp.Country).GridifyAsync(gridifyQuery, _mapper);

		return paging.ToPagedResult();
	}

	public async Task<List<User>> GetUsersByFilter(string filter)
	{
		return await _db.Users.ApplyBulkFiltering(filter, _mapper).ToListAsync();
	}

	public void RemoveUsers(List<User> users)
	{
		_db.Users.RemoveRange(users);
	}
}
