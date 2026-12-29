using Ecommerce.Api.DTOs;
using Ecommerce.Api.Models;

namespace Ecommerce.Api.Services;

public interface ITokenService
{
    AuthResponse CreateToken(AppUser user);
}
