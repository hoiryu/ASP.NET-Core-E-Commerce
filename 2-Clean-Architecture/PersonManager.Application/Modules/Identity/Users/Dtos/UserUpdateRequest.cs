using System.ComponentModel.DataAnnotations;
using PersonManager.Application.Modules.Identity.Countries.Dtos;
using PersonManager.Domain.Modules.Identity.Users;

namespace PersonManager.Application.Modules.Identity.Users.Dtos;

public class UserUpdateRequest
{
	[MinLength(1, ErrorMessage = "[Users] Name can't be blank")]
	public string? Name { get; set; }

	[MinLength(1, ErrorMessage = "[Users] Email can't be blank")]
	[EmailAddress(ErrorMessage = "[Users] Email value should be a valid email")]
	public string? Email { get; set; }
	public DateTime? DateOfBirth { get; set; }

	[EnumDataType(typeof(Gender), ErrorMessage = "[Users] Gender value is invalid")]
	public Gender? Gender { get; set; }
	public CountryReference? Country { get; set; }
	public string? Address { get; set; }
	public bool? ReceiveNewsLetters { get; set; }
}
