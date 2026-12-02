using PersonManager.Application.Common.Interfaces;
using PersonManager.Application.Countries.Queries.GetCountries;
using PersonManager.Domain.Entities;

namespace PersonManager.Application.Countries.Commands.CreateCountries;

/// <summary>
/// 국가 일괄 생성 (요청 body 는 배열, 한 건도 배열로 전달)
/// </summary>
public record CreateCountriesCommand(List<CreateCountryItem?>? Countries) : IRequest<List<CountryDto>>;

public record CreateCountryItem
{
	public string? Name { get; init; }
}

public class CreateCountriesCommandHandler(IApplicationDbContext _context)
	: IRequestHandler<CreateCountriesCommand, List<CountryDto>>
{
	public async ValueTask<List<CountryDto>> Handle(CreateCountriesCommand request, CancellationToken cancellationToken)
	{
		// 이름 중복(요청 안, DB 에 이미 있는 값)은 유니크 인덱스가 막아 전체 롤백 (ConflictException → 409)
		List<Country> countries = [.. request.Countries!.Select(item => Country.Create(item!.Name))];

		_context.Countries.AddRange(countries);
		await _context.SaveChangesAsync(cancellationToken);

		return [.. countries.Select(country => country.ToDto())];
	}
}
