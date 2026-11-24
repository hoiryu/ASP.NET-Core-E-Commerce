using PersonManager.Application.Modules.Identity.Countries;
using PersonManager.Application.Modules.Identity.Users.Dtos;
using PersonManager.Domain.Modules.Identity.Users;

namespace PersonManager.Application.Modules.Identity.Users;

/// <summary>
/// User 관련 DTO ↔ Entity 변환
/// </summary>
internal static class UserMappings
{
	public static User ToEntity(this UserCreateRequest request) =>
		User.Create(
			request.Name,
			request.Email,
			request.DateOfBirth,
			request.Gender,
			request.Country?.Id,
			request.Address,
			request.ReceiveNewsLetters
		);

	/// <summary>
	/// 요청의 null 이 아닌 값만 Entity 메서드로 변경 (null 은 "변경하지 않음")
	/// </summary>
	public static void ApplyTo(this UserUpdateRequest request, User user)
	{
		if (request.Name is not null)
			user.Rename(request.Name);
		if (request.Email is not null)
			user.ChangeEmail(request.Email);
		if (request.DateOfBirth is not null)
			user.ChangeDateOfBirth(request.DateOfBirth);
		if (request.Gender is not null)
			user.ChangeGender(request.Gender);
		if (request.Country?.Id is Guid countryId)
			user.ChangeCountry(countryId);
		if (request.Address is not null)
			user.ChangeAddress(request.Address);
		if (request.ReceiveNewsLetters is bool receiveNewsLetters)
			user.ChangeNewsLetterSubscription(receiveNewsLetters);
	}

	/// <param name="now">나이 계산 기준 시각</param>
	public static UserResponse ToResponse(this User user, DateTime now) =>
		new()
		{
			Id = user.Id,
			Name = user.Name,
			Email = user.Email,
			DateOfBirth = user.DateOfBirth,
			Country = user.Country?.ToResponse(),
			Gender = user.Gender,
			Address = user.Address,
			ReceiveNewsLetters = user.ReceiveNewsLetters,
			Age = user.GetAge(now),
		};
}
