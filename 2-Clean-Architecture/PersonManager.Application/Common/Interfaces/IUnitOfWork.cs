namespace PersonManager.Application.Common.Interfaces;

/// <summary>
/// 유스케이스의 트랜잭션 경계. Repository 는 추가·조회·삭제 표시만 하고, 저장은 유스케이스가 여기서 한 번 한다
/// </summary>
public interface IUnitOfWork
{
	/// <summary>
	/// 모든 Repository 의 추적 중인 변경을 트랜잭션 하나로 저장 (하나라도 실패하면 전체 롤백)
	/// </summary>
	Task SaveChanges();
}
