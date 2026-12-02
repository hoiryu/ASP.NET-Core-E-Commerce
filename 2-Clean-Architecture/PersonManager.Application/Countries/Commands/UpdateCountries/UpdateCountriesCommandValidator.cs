namespace PersonManager.Application.Countries.Commands.UpdateCountries;

public class UpdateCountriesCommandValidator : AbstractValidator<UpdateCountriesCommand>
{
	public UpdateCountriesCommandValidator()
	{
		// 빈 filter 는 전체 행이 대상이 되므로 거부
		RuleFor(c => c.Filter).NotEmpty().WithMessage("Filter is required");

		RuleFor(c => c.Name).NotEmpty().WithMessage("[Countries] Name can't be blank").When(c => c.Name is not null);
	}
}
