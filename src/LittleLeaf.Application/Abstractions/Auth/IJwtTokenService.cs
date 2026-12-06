using LittleLeaf.Domain.Entities;

namespace LittleLeaf.Application.Abstractions.Auth;

public interface IJwtTokenService
{
    string CreateToken(User user);
}
