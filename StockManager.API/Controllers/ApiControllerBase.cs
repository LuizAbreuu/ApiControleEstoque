using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using StockManager.Application.Common;

namespace StockManager.API.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Id do usuário autenticado (claim NameIdentifier do JWT).
    /// Lança UnauthorizedAccessException (HTTP 401) se o token não tiver o claim.
    /// </summary>
    protected Guid CurrentUserId
    {
        get
        {
            var value = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(value, out var id)
                ? id
                : throw new UnauthorizedAccessException("Token sem identificação de usuário.");
        }
    }

    /// <summary>
    /// Converte uma falha de <see cref="Result"/> no status HTTP adequado ao código de erro.
    /// </summary>
    protected IActionResult Failure(string? error, string? code)
    {
        var body = new { Error = error, Code = code };

        return code switch
        {
            "NOT_FOUND" => NotFound(body),
            "CONFLICT" => Conflict(body),
            "UNAUTHORIZED" => Unauthorized(body),
            "FORBIDDEN_SELF_CHANGE" => UnprocessableEntity(body),
            _ => BadRequest(body)
        };
    }

    protected IActionResult Failure(Result result) => Failure(result.Error, result.ErrorCode);
    protected IActionResult Failure<T>(Result<T> result) => Failure(result.Error, result.ErrorCode);
}
