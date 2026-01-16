using Microsoft.AspNetCore.Mvc;

namespace PlannerApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private ConnectToDb _db;
    private readonly ILogger<AuthController> _logger;

    public AuthController(ILogger<AuthController> logger)
    {
        _logger = logger;
        _db = new ConnectToDb();
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
            {
                return BadRequest(new { success = false, message = "Логин и пароль обязательны" });
            }

            bool isValid = _db.ValidateUser(request.Username, request.Password);

            if (isValid)
            {
                var user = _db.GetUserByLogin(request.Username);

                var userResponse = new
                {
                    id = user?.guid,
                    login = user?.login
                };

                return Ok(new
                {
                    success = true,
                    message = "Успешный вход",
                    redirectUrl = "/",
                    user = userResponse
                });
            }
            else
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Неверный логин или пароль"
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при входе пользователя");
            return StatusCode(500, new
            {
                success = false,
                message = "Внутренняя ошибка сервера"
            });
        }
    }

    [HttpGet("check")]
    public IActionResult CheckAuth()
    {
        return Ok(new
        {
            isAuthenticated = false,
            timestamp = DateTime.UtcNow
        });
    }
}

public class LoginRequest
{
    public string Username { get; set; }
    public string Password { get; set; }
}