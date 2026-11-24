using PersonManager.Application.Common.Exceptions;
using PersonManager.Application.Common.Helpers;
using PersonManager.Application.Common.Interfaces;
using PersonManager.Application.Common.Logging;
using PersonManager.Application.Common.Queries;
using PersonManager.Application.Modules.Identity.Countries;
using PersonManager.Application.Modules.Identity.Users.Dtos;
using PersonManager.Domain.Modules.Identity.Users;

namespace PersonManager.Application.Modules.Identity.Users;

public class UsersService(
	IUsersRepository _usersRepository,
	ICountriesRepository _countriesRepository,
	IUnitOfWork _unitOfWork,
	TimeProvider _timeProvider
) : IUsersService
{
	[LogExecutionTime(nameof(userCreateRequests))]
	public async Task<List<UserResponse>> CreateUsers(List<UserCreateRequest> userCreateRequests)
	{
		// 저장 전에 전체를 검증 (하나라도 실패하면 아무것도 저장하지 않음)
		ValidationHelper.ModelValidation(userCreateRequests);

		List<Guid> countryIds = [.. userCreateRequests.Select(temp => temp.Country?.Id).OfType<Guid>().Distinct()];
		await EnsureCountriesExist(countryIds);

		// AddRange + SaveChanges 한 번 (트랜잭션 하나라서 하나라도 실패하면 전체 롤백)
		List<User> users = [.. userCreateRequests.Select(temp => temp.ToEntity())];
		_usersRepository.AddUsers(users);
		await _unitOfWork.SaveChanges();

		// 응답에 Country 를 담기 위해 로드
		await _usersRepository.LoadCountries(users);

		DateTime now = Now();
		return [.. users.Select(user => user.ToResponse(now))];
	}

	[LogExecutionTime(nameof(query))]
	public async Task<PagedResult<UserResponse>> GetUsers(ListQuery query)
	{
		PagedResult<User> users = await _usersRepository.GetUsers(query);

		DateTime now = Now();
		return new PagedResult<UserResponse>(users.Count, users.Data.Select(user => user.ToResponse(now)));
	}

	[LogExecutionTime(nameof(filter))]
	public async Task<int> UpdateUsers(string? filter, UserUpdateRequest userUpdateRequest)
	{
		ValidationHelper.FilterValidation(filter);

		ValidationHelper.ModelValidation(userUpdateRequest);

		if (userUpdateRequest.Country?.Id is Guid countryId)
			await EnsureCountriesExist([countryId]);

		// 대상을 읽어 Entity 메서드로 변경 → SaveChanges 한 번 (트랜잭션 하나라서 하나라도 실패하면 전체 롤백)
		List<User> users = await _usersRepository.GetUsersByFilter(filter);

		foreach (User user in users)
			userUpdateRequest.ApplyTo(user);

		// email 을 여러 행에 같은 값으로 바꾸거나 이미 있는 값이면 유니크 인덱스 위반 (ConflictException → 409)
		await _unitOfWork.SaveChanges();

		return users.Count;
	}

	[LogExecutionTime(nameof(filter))]
	public async Task<int> DeleteUsers(string? filter)
	{
		ValidationHelper.FilterValidation(filter);

		// 대상을 읽어 삭제 표시 → SaveChanges 한 번 (삭제 규칙이 생기면 Remove 전에 Entity 메서드로 검사)
		List<User> users = await _usersRepository.GetUsersByFilter(filter);

		_usersRepository.RemoveUsers(users);
		await _unitOfWork.SaveChanges();

		return users.Count;
	}

	/// <summary>
	/// 참조할 country id 가 모두 있는지 쿼리 한 번으로 확인 (ids 는 중복 없이 전달)
	/// </summary>
	private async Task EnsureCountriesExist(List<Guid> countryIds)
	{
		if (countryIds.Count > 0 && !await _countriesRepository.ExistsCountriesByIds(countryIds))
			throw new InvalidRequestException("Given country id doesn't exist");
	}

	// 나이 계산 기준 시각 (기존 DateTime.Now 와 같은 로컬 시각)
	private DateTime Now() => _timeProvider.GetLocalNow().DateTime;
}
