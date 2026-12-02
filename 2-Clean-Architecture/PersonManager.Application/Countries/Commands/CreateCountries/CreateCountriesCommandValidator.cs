namespace PersonManager.Application.Countries.Commands.CreateCountries;

/// <summary>
/// 저장 전에 전체를 검증 (하나라도 실패하면 아무것도 저장하지 않음)
/// </summary>
public class CreateCountriesCommandValidator : AbstractValidator<CreateCountriesCommand>
{
	public CreateCountriesCommandValidator()
	{
		RuleFor(c => c.Countries).NotEmpty().WithMessage("At least one country is required");

		RuleForEach(c => c.Countries)
			.NotNull()
			.WithMessage("Request body is required")
			.ChildRules(item => item.RuleFor(i => i!.Name).NotEmpty().WithMessage("[Countries] Name can't be blank"));
	}
}
