using Grpc.Core;
using MediatR;
using Microsoft.AspNetCore.Authorization; // <-- Agregado
using SuperGiros.Transfer.Application.UseCases.Features.Users.Commands.ChangeUserState;
using SuperGiros.Transfer.Application.UseCases.Features.Users.Commands.CreateUser;
using SuperGiros.Transfer.Application.UseCases.Features.Users.Commands.UpdateUser;
using SuperGiros.Transfer.Application.UseCases.Features.Users.Querys.GetUser;
using SuperGiros.Transfer.Application.UseCases.Features.Users.Querys.GetUserByUsername;
using SuperGiros.Transfer.Services.gRPC.Commons.Auth;
using SuperGiros.Transfer.Services.gRPC.Protos;

namespace SuperGiros.Transfer.Services.gRPC.Services
{
    [Authorize] // <-- Candado general
    public class UserService : UserServices.UserServicesBase
    {
        private readonly IMediator _mediator;
        private readonly ITokenService _tokenService;

        public UserService(IMediator mediator, ITokenService tokenService)
        {
            _mediator = mediator;
            _tokenService = tokenService;
        }

        // 🔓 ABIERTO PARA TODOS
        [AllowAnonymous]
        public override async Task<LoginResponse> Login(LoginRequest request, ServerCallContext context)
        {
            var user = await _mediator.Send(new GetUserByUsernameQuery(request.Username));

            // 1. EL CIERRE DEL HUECO DE SEGURIDAD (Validación estricta de Hash)
            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                return new LoginResponse { Success = false, Message = "Credenciales inválidas" };
            }

            // 2. SOLUCIÓN A LOS NÚMEROS (Forzamos la conversión a Texto)
            string roleName = user.Role.ToString();

            // Si el rol llega como un número (ej: "0"), lo convertimos a su nombre ("Admin")
            if (int.TryParse(roleName, out int roleNumber))
            {
                roleName = Enum.GetName(typeof(SuperGiros.Transfer.Domain.Enums.UserRole), roleNumber) ?? "User";
            }
            else if (Enum.TryParse<SuperGiros.Transfer.Domain.Enums.UserRole>(roleName, true, out var parsedRole))
            {
                roleName = parsedRole.ToString();
            }

            // Generamos el token con el texto correcto para que React lo entienda
            var token = _tokenService.GenerateToken(user.Username, roleName);

            return new LoginResponse
            {
                Success = true,
                Token = token,
                Message = "Login exitoso",
                Role = roleName
            };
        }

        // 🔒 Solo Admin (crear perfiles)
        [Authorize(Roles = "Admin")]
        public override async Task<CreateUserResponse> CreateUser(CreateUserRequest request, ServerCallContext context)
        {
            var command = new CreateUserCommand
            {
                Username = request.Username,
                Password = request.Password,
                Role = request.Role
            };

            var userId = await _mediator.Send(command);

            return new CreateUserResponse
            {
                Id = userId,
                Message = "Usuario creado exitosamente con auditoría inicial"
            };
        }

        // 🔒 Solo Admin (modificar perfiles)
        [Authorize(Roles = "Admin")]
        public override async Task<UpdateUserResponse> UpdateUser(UpdateUserRequest request, ServerCallContext context)
        {
            var command = new UpdateUserCommand
            {
                Id = request.Id,
                Username = request.Username,
                Password = request.Password,
                Role = request.Role
            };

            var result = await _mediator.Send(command);

            return new UpdateUserResponse
            {
                Success = result,
                Message = result ? "Perfil actualizado correctamente" : "No se pudo actualizar el usuario"
            };
        }

        // ✔️ Admin y User pueden listar a los usuarios (Ej. para asignar cajeros a giros)
        [Authorize(Roles = "Admin, User")]
        public override async Task<GetUsersResponse> GetUsers(GetUsersRequest request, ServerCallContext context)
        {
            var users = await _mediator.Send(new GetUsersQuery());
            var response = new GetUsersResponse();

            foreach (var user in users)
            {
                response.Users.Add(new GetUsersResponse.Types.UserInfo
                {
                    Id = user.Id,
                    Username = user.Username,
                    Role = user.Role,
                    State = (int)user.State
                });
            }

            return response;
        }

        // 🔒 Solo Admin puede suspender a otros usuarios
        [Authorize(Roles = "Admin")]
        public override async Task<ChangeUserStateResponse> ChangeUserState(ChangeUserStateRequest request, ServerCallContext context)
        {
            var command = new ChangeUserStateCommand
            {
                Id = request.Id,
                NewState = (Domain.Enums.State)request.NewState
            };

            var result = await _mediator.Send(command);

            return new ChangeUserStateResponse
            {
                Success = result,
                Message = result ? "Estado de usuario modificado" : "Error al cambiar el estado"
            };
        }
    }
}