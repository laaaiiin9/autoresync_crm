using AutoResync.api.DTOs.Auth;
using AutoResync.api.Interfaces.Auth;
using AutoResync.domain.Enums;
using AutoResync.domain.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoResync.api.Controllers.Auth;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ITenantContext _tenantContext;

    public AuthController(IAuthService authService, ITenantContext tenantContext)
    {
        _authService = authService;
        _tenantContext = tenantContext;
    }

    /// <summary>
    /// Unified login endpoint for both Super Admin and Tenant users. No tenant code required.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _authService.LoginAsync(request, ipAddress, cancellationToken);
        return Ok(result);
    }

    [HttpPost("refresh")]
    [Authorize]
    public async Task<ActionResult<AuthResponseDto>> Refresh(
        [FromBody] RefreshTokenRequestDto request,
        CancellationToken cancellationToken)
    {
        if (_tenantContext.AccountScope != AccountScope.Tenant || !_tenantContext.TenantId.HasValue)
        {
            return BadRequest(new { message = "Refresh tokens are only supported for tenant sessions." });
        }

        var result = await _authService.RefreshTenantTokenAsync(_tenantContext.TenantId.Value, request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(
        [FromBody] RefreshTokenRequestDto? request,
        CancellationToken cancellationToken)
    {
        if (_tenantContext.AccountScope == AccountScope.Tenant
            && _tenantContext.TenantId.HasValue
            && _tenantContext.UserId.HasValue)
        {
            await _authService.LogoutTenantAsync(
                _tenantContext.TenantId.Value,
                _tenantContext.UserId.Value,
                request?.RefreshToken,
                cancellationToken);
        }

        return NoContent();
    }

    [HttpPost("terms/accept")]
    [Authorize]
    public async Task<IActionResult> AcceptTerms(
        [FromBody] AcceptTermsRequestDto request,
        CancellationToken cancellationToken)
    {
        if (_tenantContext.AccountScope != AccountScope.Tenant || !_tenantContext.TenantId.HasValue)
        {
            return BadRequest(new { message = "Terms acceptance is only applicable to tenant accounts." });
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        await _authService.AcceptTermsAsync(
            _tenantContext.TenantId.Value,
            request.TermsVersionId,
            _tenantContext.UserId,
            _tenantContext.Email,
            ipAddress,
            cancellationToken);

        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        return Ok(new
        {
            userId = _tenantContext.UserId,
            email = _tenantContext.Email,
            accountScope = _tenantContext.AccountScope?.ToString(),
            tenantId = _tenantContext.TenantId,
            authorizedBranchIds = _tenantContext.AuthorizedBranchIds,
            roles = User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(c => c.Value).ToList(),
            permissions = User.FindAll("permission").Select(c => c.Value).ToList()
        });
    }
}
