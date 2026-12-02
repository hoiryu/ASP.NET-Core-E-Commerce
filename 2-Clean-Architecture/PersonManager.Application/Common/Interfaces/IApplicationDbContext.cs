using PersonManager.Domain.Entities;

namespace PersonManager.Application.Common.Interfaces;

/// <summary>
/// 핸들러가 직접 쓰는 DbContext (Infrastructure 의 ApplicationDbContext 가 구현). Repository 를 두지 않는다
/// 저장 시 DB 제약 위반은 Application 예외(ConflictException·ValidationException)로 변환된다
/// </summary>
public interface IApplicationDbContext
{
	DbSet<User> Users { get; }

	DbSet<Country> Countries { get; }

	Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
