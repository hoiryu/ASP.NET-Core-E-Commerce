namespace PersonManager.Application.Countries.Commands.DeleteCountries;

public class DeleteCountriesCommandValidator : AbstractValidator<DeleteCountriesCommand>
{
	public DeleteCountriesCommandValidator()
	{
		// 빈 filter 는 전체 행이 대상이 되므로 거부
		RuleFor(c => c.Filter).NotEmpty().WithMessage("Filter is required");
	}
}
