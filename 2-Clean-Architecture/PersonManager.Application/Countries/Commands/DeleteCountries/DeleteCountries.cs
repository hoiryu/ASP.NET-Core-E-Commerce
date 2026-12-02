using PersonManager.Application.Common.Interfaces;
using PersonManager.Domain.Entities;

namespace PersonManager.Application.Countries.Commands.DeleteCountries;

/// <summary>
/// filter 에 맞는 국가 일괄 삭제
/// </summary>
public record DeleteCountriesCommand(string? Filter) : IRequest<int>;

public class DeleteCountriesCommandHandler(IApplicationDbContext _context, IListQueryService _listQuery)
	: IRequestHandler<DeleteCountriesCommand, int>
{
	public async ValueTask<int> Handle(DeleteCountriesCommand request, CancellationToken cancellationToken)
	{
		// 대상을 읽어 삭제 표시 → SaveChanges 한 번 (삭제 규칙이 생기면 Remove 전에 Entity 메서드로 검사)
		// 참조하는 User 의 CountryId 는 DB FK(ON DELETE SET NULL) 가 null 로 변경
		List<Country> countries = await _listQuery
			.ApplyFilter(_context.Countries, request.Filter!)
			.ToListAsync(cancellationToken);

		_context.Countries.RemoveRange(countries);
		await _context.SaveChangesAsync(cancellationToken);

		return countries.Count;
	}
}
