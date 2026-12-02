using PersonManager.Application.Common.Dtos;

namespace PersonManager.Application.Common.Interfaces;

/// <summary>
/// 목록 조회 조건(filter·orderBy·page) 적용. filter·orderBy 문법과 허용 필드는 구현(Infrastructure/Gridify)이 정한다
/// 허용되지 않은 필드·잘못된 문법이면 ValidationException (→ 400)
/// </summary>
public interface IListQueryService
{
	/// <summary>
	/// filter·정렬·페이징을 적용해 COUNT 와 현재 페이지를 조회 (orderBy 가 비면 id 순)
	/// </summary>
	Task<PagedResult<T>> ToPagedResultAsync<T>(
		IQueryable<T> source,
		ListQuery query,
		CancellationToken cancellationToken
	);

	/// <summary>
	/// filter 만 적용 (일괄 수정·삭제 대상 선택)
	/// </summary>
	IQueryable<T> ApplyFilter<T>(IQueryable<T> source, string filter);
}
