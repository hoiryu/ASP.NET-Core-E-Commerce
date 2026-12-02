using PersonManager.Application.Common.Interfaces;
using PersonManager.Domain.Entities;

namespace PersonManager.Application.Users.Commands.DeleteUsers;

/// <summary>
/// filter 에 맞는 사용자 일괄 삭제
/// </summary>
public record DeleteUsersCommand(string? Filter) : IRequest<int>;

public class DeleteUsersCommandHandler(IApplicationDbContext _context, IListQueryService _listQuery)
	: IRequestHandler<DeleteUsersCommand, int>
{
	public async ValueTask<int> Handle(DeleteUsersCommand request, CancellationToken cancellationToken)
	{
		// 대상을 읽어 삭제 표시 → SaveChanges 한 번
		// 같은 Id 의 로그인 계정과 Identity 부가 테이블 행은 FK cascade 로 DB 가 함께 지운다
		List<User> users = await _listQuery.ApplyFilter(_context.Users, request.Filter!).ToListAsync(cancellationToken);

		_context.Users.RemoveRange(users);
		await _context.SaveChangesAsync(cancellationToken);

		return users.Count;
	}
}
