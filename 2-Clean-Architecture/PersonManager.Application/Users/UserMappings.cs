using PersonManager.Application.Countries;
using PersonManager.Application.Users.Commands.UpdateUsers;
using PersonManager.Application.Users.Queries.GetUsers;
using PersonManager.Domain.Entities;

namespace PersonManager.Application.Users;

/// <summary>
/// User ↔ DTO·Command 변환
/// </summary>
internal static class UserMappings
{
	/// <param name="now">나이 계산 기준 시각</param>
	public static UserDto ToDto(this User user, DateTime now) =>
		new()
		{
			Id = user.Id,
			Name = user.Name,
			Email = user.Email,
			DateOfBirth = user.DateOfBirth,
			Country = user.Country?.ToDto(),
			Gender = user.Gender,
			Address = user.Address,
			ReceiveNewsLetters = user.ReceiveNewsLetters,
			Age = user.GetAge(now),
		};

	/// <summary>
	/// 요청의 null 이 아닌 값만 Entity 메서드로 변경 (null 은 "변경하지 않음")
	/// </summary>
	public static void ApplyTo(this UpdateUsersCommand command, User user)
	{
		if (command.Name is not null)
			user.Rename(command.Name);
		if (command.Email is not null)
			user.ChangeEmail(command.Email);
		if (command.DateOfBirth is not null)
			user.ChangeDateOfBirth(command.DateOfBirth);
		if (command.Gender is not null)
			user.ChangeGender(command.Gender);
		if (command.Country?.Id is Guid countryId)
			user.ChangeCountry(countryId);
		if (command.Address is not null)
			user.ChangeAddress(command.Address);
		if (command.ReceiveNewsLetters is bool receiveNewsLetters)
			user.ChangeNewsLetterSubscription(receiveNewsLetters);
	}

	// 나이 계산 기준 시각 (로컬 시각)
	public static DateTime LocalNow(this TimeProvider timeProvider) => timeProvider.GetLocalNow().DateTime;
}
