using PersonManager.Domain.Modules.Identity.Users;

namespace PersonManager.Infrastructure.Data.Seeds;

// Seed JSON 한 행. Entity 는 setter 가 private 이라 JSON 으로 바로 만들 수 없어 이 형태로 읽어 HasData 에 넘긴다
// (HasData 는 속성 이름으로 매칭하므로 Entity 와 이름·타입을 맞춘다)

internal sealed record CountrySeedRow(Guid Id, string Name);

internal sealed record UserSeedRow(
	Guid Id,
	string Name,
	string Email,
	DateTime? DateOfBirth,
	Gender? Gender,
	Guid? CountryId,
	string? Address,
	bool ReceiveNewsLetters
);
