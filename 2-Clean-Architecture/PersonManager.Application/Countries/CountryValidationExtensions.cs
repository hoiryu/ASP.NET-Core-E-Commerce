using PersonManager.Application.Common.Interfaces;

namespace PersonManager.Application.Countries;

internal static class CountryValidationExtensions
{
	extension<T>(IRuleBuilder<T, CountryReference?> ruleBuilder)
	{
		/// <summary>
		/// 참조하는 country id 가 DB 에 있는지 확인 (country 를 지정하지 않으면 통과)
		/// </summary>
		public IRuleBuilderOptions<T, CountryReference?> MustExist(IApplicationDbContext context) =>
			ruleBuilder
				.MustAsync(
					async (country, cancellationToken) =>
						country is null || await context.Countries.AnyAsync(c => c.Id == country.Id, cancellationToken)
				)
				.WithMessage("Given country id doesn't exist");
	}
}
