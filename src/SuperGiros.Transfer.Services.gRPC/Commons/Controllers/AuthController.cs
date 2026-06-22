using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using SuperGiros.Transfer.Services.gRPC.Commons.Auth;
using SuperGiros.Transfer.Application.UseCases.Features.Users.Querys.GetUserByUsername;
using SuperGiros.Transfer.Domain.Enums; // <-- Agregado para leer la capitalización correcta del Enum

namespace SuperGiros.Transfer.Services.gRPC.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly ITokenService _tokenService;
        private readonly IMediator _mediator;

        public AuthController(ITokenService tokenService, IMediator mediator)
        {
            _tokenService = tokenService;
            _mediator = mediator;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginModels.LoginRequest request)
        {
            var user = await _mediator.Send(new GetUserByUsernameQuery(request.Username));

            // Validación con BCrypt (Guía 07)
            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                return Unauthorized(new LoginModels.LoginResponse
                {
                    // Auditoría de seguridad: queda registrado quién intentó entrar
                    // _logger.LogWarning("Intento de login fallido para el usuario: {Username}", request.Username);
                    IsSuccess = false,
                    Message = "Credenciales inválidas"
                });
            }

            // ==========================================================
            // FIX: ESTANDARIZACIÓN DE ROLES PARA gRPC
            // ==========================================================
            // El parámetro 'true' ignora si en la BD dice "admin" o "ADMIN"
            if (Enum.TryParse<UserRole>(user.Role, true, out var parsedRole))
            {
                // parsedRole.ToString() inyectará exactamente "Admin" o "User" respetando tu Enum
                var token = _tokenService.GenerateToken(user.Username, parsedRole.ToString());

                return Ok(new LoginModels.LoginResponse
                {
                    IsSuccess = true,
                    Token = token,
                    Message = "Autenticación exitosa",
                    ExpiresAt = DateTime.UtcNow.AddHours(1)
                });
            }
            else
            {
                // Candado extra por si alguien escribe una locura en la BD de roles
                return Unauthorized(new LoginModels.LoginResponse
                {
                    IsSuccess = false,
                    Message = "El rol asignado en la base de datos no es válido."
                });
            }
        }
    }
}