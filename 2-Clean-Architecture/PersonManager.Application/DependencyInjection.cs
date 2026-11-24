using Microsoft.Extensions.DependencyInjection;
using PersonManager.Application.Modules.Identity.Countries;
using PersonManager.Application.Modules.Identity.Users;

namespace PersonManager.Application;

public static class DependencyInjection
{
	/// <summary>
	/// 서비스를 등록. 모듈을 추가하면 서비스를 여기에 함께 등록한다
	/// [LogExecutionTime] 실행 시간 로깅은 Infrastructure 의 AddExecutionTimeLogging 이 프록시로 감싸 처리
	/// </summary>
	public static IServiceCollection AddApplication(this IServiceCollection services)
	{
		// 현재 시각 (테스트에서는 FakeTimeProvider 로 교체)
		services.AddSingleton(TimeProvider.System);

		// Countries
		services.AddScoped<ICountriesService, CountriesService>();

		// Users
		services.AddScoped<IUsersService, UsersService>();

		return services;
	}
}
