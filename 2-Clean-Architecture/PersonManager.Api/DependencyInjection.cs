using System.Text.Json.Serialization;
using Mediator;
using PersonManager.Api.Common;
using PersonManager.Application.Common.Behaviours;
using PersonManager.Application.Common.Interfaces;
using PersonManager.Application.Users.Commands.RegisterUser;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
	extension(IHostApplicationBuilder builder)
	{
		/// <summary>
		/// Mediator(핸들러·Behaviours), 현재 사용자(IUser), 예외 → ProblemDetails, JSON·라우팅 설정
		/// </summary>
		public void AddApiServices()
		{
			// Mediator 소스 생성기가 Application 어셈블리의 요청·핸들러를 찾아 등록 코드를 컴파일 시점에 만든다
			builder.Services.AddMediator(
				(MediatorOptions options) =>
				{
					// 핸들러가 요청 Scope 의 DbContext 를 쓰므로 Scoped
					options.ServiceLifetime = ServiceLifetime.Scoped;
					options.Assemblies = [typeof(RegisterUserCommand)];
					// 배열 순서가 실행 순서 (바깥 → 안쪽)
					options.PipelineBehaviors =
					[
						typeof(LoggingBehaviour<,>),
						typeof(UnhandledExceptionBehaviour<,>),
						typeof(AuthorizationBehaviour<,>),
						typeof(ValidationBehaviour<,>),
						typeof(PerformanceBehaviour<,>),
					];
				}
			);

			// 현재 로그인 사용자 (Application 은 IUser 만 앎)
			builder.Services.AddHttpContextAccessor();
			builder.Services.AddScoped<IUser, CurrentUser>();

			// 오류 응답을 ProblemDetails(RFC 9457) 형식으로 통일
			builder.Services.AddProblemDetails();
			builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

			// Enum 을 문자열로 직렬화
			builder.Services.ConfigureHttpJsonOptions(options =>
				options.SerializerOptions.Converters.Add(new JsonStringEnumConverter())
			);

			// 생성되는 URL 을 소문자로
			builder.Services.AddRouting(options => options.LowercaseUrls = true);
		}
	}
}
