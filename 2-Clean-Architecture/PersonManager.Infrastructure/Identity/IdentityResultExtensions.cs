using Microsoft.AspNetCore.Identity;
using PersonManager.Application.Common.Dtos;

namespace PersonManager.Infrastructure.Identity;

public static class IdentityResultExtensions
{
	public static Result ToApplicationResult(this IdentityResult result) =>
		result.Succeeded ? Result.Success() : Result.Failure(result.Errors.Select(e => e.Description));
}
