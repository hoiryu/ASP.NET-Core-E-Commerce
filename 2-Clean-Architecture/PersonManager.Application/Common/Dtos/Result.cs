namespace PersonManager.Application.Common.Dtos;

/// <summary>
/// Identity 작업 결과 (템플릿의 Result)
/// </summary>
public class Result
{
	internal Result(bool succeeded, IEnumerable<string> errors)
	{
		Succeeded = succeeded;
		Errors = [.. errors];
	}

	public bool Succeeded { get; init; }

	public string[] Errors { get; init; }

	public static Result Success() => new(true, []);

	public static Result Failure(IEnumerable<string> errors) => new(false, errors);
}
