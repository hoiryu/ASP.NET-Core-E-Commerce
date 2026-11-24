using PersonManager.Application.Common.Queries;
using PersonManager.Domain.Modules.Identity.Users;

namespace PersonManager.Application.Modules.Identity.Users;

public interface IUsersRepository
{
	/// <summary>
	/// 추가 대상으로 표시 (IUnitOfWork.SaveChanges 에서 INSERT)
	/// </summary>
	void AddUsers(List<User> users);

	/// <summary>
	/// 응답에 담을 Country 를 쿼리 한 번으로 읽어 users 의 Country 에 채움
	/// </summary>
	Task LoadCountries(List<User> users);

	Task<PagedResult<User>> GetUsers(ListQuery query);

	/// <summary>
	/// filter 에 맞는 User 를 모두 조회 (반환된 Entity 를 바꾸거나 Remove 하면 IUnitOfWork.SaveChanges 에서 저장)
	/// </summary>
	Task<List<User>> GetUsersByFilter(string filter);

	/// <summary>
	/// 삭제 대상으로 표시 (IUnitOfWork.SaveChanges 에서 DELETE)
	/// </summary>
	void RemoveUsers(List<User> users);
}
