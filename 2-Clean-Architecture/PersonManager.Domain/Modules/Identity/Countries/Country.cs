using PersonManager.Domain.Common;

namespace PersonManager.Domain.Modules.Identity.Countries;

public class Country
{
	public const int NameMaxLength = 100;

	// EF Core 가 DB 에서 읽을 때 사용. 코드에서는 Create 로만 만든다
	private Country() { }

	public Guid Id { get; private set; }

	public string Name { get; private set; } = null!;

	public static Country Create(string? name) => new() { Name = ValidateName(name) };

	public void Rename(string name) => Name = ValidateName(name);

	private static string ValidateName(string? name)
	{
		Guard.NotBlank(name, "[Countries] Name can't be blank");
		return Guard.MaxLength(name, NameMaxLength, $"[Countries] Name can't exceed {NameMaxLength} characters")!;
	}
}
