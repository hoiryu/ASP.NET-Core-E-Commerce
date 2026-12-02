using PersonManager.Application.Common.Dtos;
using PersonManager.Application.Common.Interfaces;
using PersonManager.Domain.Entities;

namespace PersonManager.Application.Countries.Queries.GetCountries;

public record GetCountriesQuery(ListQuery Query) : IRequest<PagedResult<CountryDto>>;

public class GetCountriesQueryHandler(IApplicationDbContext _context, IListQueryService _listQuery)
	: IRequestHandler<GetCountriesQuery, PagedResult<CountryDto>>
{
	public async ValueTask<PagedResult<CountryDto>> Handle(
		GetCountriesQuery request,
		CancellationToken cancellationToken
	)
	{
		PagedResult<Country> countries = await _listQuery.ToPagedResultAsync(
			_context.Countries.AsNoTracking(),
			request.Query,
			cancellationToken
		);

		return new PagedResult<CountryDto>(countries.Count, countries.Data.Select(country => country.ToDto()));
	}
}
