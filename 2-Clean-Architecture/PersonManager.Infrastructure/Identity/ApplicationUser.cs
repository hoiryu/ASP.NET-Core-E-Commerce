using Microsoft.AspNetCore.Identity;

namespace PersonManager.Infrastructure.Identity;

/// <summary>
/// User 의 로그인 계정 (ASP.NET Core Identity). Domain User(users) 와 같은 Id 로 별도 테이블(asp_net_users)에 저장된다
/// 계정명(UserName)은 email 이다 (MapIdentityApi 의 email 로그인). Email 은 Domain User.Email 과 같은 값으로 맞춘다
/// </summary>
public class ApplicationUser : IdentityUser<Guid> { }
