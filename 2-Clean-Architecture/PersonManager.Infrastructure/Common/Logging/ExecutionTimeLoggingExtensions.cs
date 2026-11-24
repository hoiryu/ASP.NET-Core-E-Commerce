using System.Reflection;
using Castle.DynamicProxy;
using Microsoft.Extensions.DependencyInjection;
using PersonManager.Application.Common.Logging;

namespace PersonManager.Infrastructure.Common.Logging;

public static class ExecutionTimeLoggingExtensions
{
	// 생성한 프록시 타입을 캐시하므로 하나만 공유
	private static readonly ProxyGenerator Generator = new();

	/// <summary>
	/// 이미 등록된 서비스 중 [LogExecutionTime] 메서드가 있는 구현을 로깅 인터셉터를 거치는 프록시로 감싼다
	/// 서비스 등록(AddApplication 등)이 모두 끝난 뒤 마지막에 호출한다
	/// </summary>
	public static IServiceCollection AddExecutionTimeLogging(this IServiceCollection services)
	{
		services.AddSingleton<ExecutionTimeLoggingInterceptor>(); // 상태(메서드별 캐시)만 있어 하나만 공유

		List<ServiceDescriptor> targets =
		[
			.. services.Where(descriptor =>
				descriptor.ServiceType.IsInterface
				&& !descriptor.IsKeyedService
				&& descriptor.ImplementationType is Type implementation
				&& HasLoggedMethod(implementation)
			),
		];

		foreach (ServiceDescriptor descriptor in targets)
		{
			Type serviceType = descriptor.ServiceType;
			Type implementationType = descriptor.ImplementationType!;

			// 구현은 자기 타입으로 등록하고, 인터페이스는 구현을 감싼 프록시로 교체
			services.Remove(descriptor);
			services.Add(new ServiceDescriptor(implementationType, implementationType, descriptor.Lifetime));
			services.Add(
				new ServiceDescriptor(
					serviceType,
					sp =>
						Generator.CreateInterfaceProxyWithTarget(
							serviceType,
							sp.GetRequiredService(implementationType),
							sp.GetRequiredService<ExecutionTimeLoggingInterceptor>()
						),
					descriptor.Lifetime
				)
			);
		}

		return services;
	}

	private static bool HasLoggedMethod(Type type) =>
		type.GetMethods(BindingFlags.Instance | BindingFlags.Public)
			.Any(method => method.IsDefined(typeof(LogExecutionTimeAttribute)));
}
