using Module.User.Application.Common.Results;
using Module.User.Application.DTO;

namespace Module.User.Application.Interfaces.Services;

public interface IAuthService
{
    Task<Result<RegisterResponseDto>> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken = default);
}
