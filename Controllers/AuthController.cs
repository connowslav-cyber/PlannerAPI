using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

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

    // POST: api/auth/login
    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
            {
                return BadRequest(new { success = false, message = "Логин и пароль обязательны" });
            }

            // Проверяем пользователя в базе данных
            bool isValid = _db.ValidateUser(request.Username, request.Password);

            if (isValid)
            {
                // Получаем информацию о пользователе
                var user = _db.GetUserByLogin(request.Username);

                // Здесь можно создать JWT токен или сессию
                // Для простоты возвращаем успех и перенаправление
                return Ok(new
                {
                    success = true,
                    message = "Успешный вход",
                    redirectUrl = "/index.html",
                    user = new
                    {
                        id = user.guid,
                        login = user.login
                    }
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

    // GET: api/auth/check (проверка авторизации)
    [HttpGet("check")]
    public IActionResult CheckAuth()
    {
        // Здесь можно проверить токен или сессию
        // Пока возвращаем false
        return Ok(new { isAuthenticated = false });
    }
}

// Модели для запросов
public class LoginRequest
{
    public string Username { get; set; }
    public string Password { get; set; }
}

public class RegisterRequest
{
    public string Username { get; set; }
    public string Password { get; set; }
    public string ConfirmPassword { get; set; }
}