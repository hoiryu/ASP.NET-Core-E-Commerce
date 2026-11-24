using PersonManager.Application.Common.Interfaces;
using PersonManager.Infrastructure.Common.Extensions;

namespace PersonManager.Infrastructure.Data;

/// <summary>
/// 요청(Scope) 하나의 AppDbContext 를 모든 Repository 가 공유하므로 SaveChanges 한 번이 트랜잭션 하나가 된다
/// </summary>
public class UnitOfWork(AppDbContext _db) : IUnitOfWork
{
	/// <summary>
	/// 추가는 INSERT, 바뀐 컬럼은 UPDATE, 삭제 표시는 DELETE 로 배치 실행하고 DB 예외는 Application 예외로 변환
	/// </summary>
	public async Task SaveChanges()
	{
		await _db.SaveChangesAsync().TranslateDbExceptions();
	}
}
