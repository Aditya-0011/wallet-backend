using Microsoft.AspNetCore.Mvc;
using Models;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Utils;

namespace Controllers;

[Route("/")]
[ApiController]
public class AuthController(Database database, Token token, IPasswordHasher<User> passwordHasher) : ControllerBase
{
    private readonly Database _database = database;
    private readonly Token _token = token;
    private readonly IPasswordHasher<User> _passwordHasher = passwordHasher;

    [HttpGet("status")]
    public IActionResult GetStatus()
    {
        try
        {
            using var conn = _database.GetConnection();
            conn.Open();
            return Ok(new { Status = "Online", Database = "Connected" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Status = "Offline", Database = "Disconnected", Error = ex.Message });
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] Login data)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            using var conn = _database.GetConnection();

            var userCount = await conn.QuerySingleAsync<int>("select count(*) from accounts");

            if (userCount == 0)
            {
                var newUser = new User { Email = data.Email };
                var passwordHash = _passwordHasher.HashPassword(newUser, data.Password);

                var (Id, Error) = await conn.QuerySingleAsync<(int Id, short Error)>(
                    "select * from create_user(@p_email, @p_password)",
                    new { p_email = data.Email, p_password = passwordHash }
                );


                var token = _token.GenerateToken(new User { Id = Id });
                return Ok(new
                {
                    Token = token,
                });

            }
            else
            {
                var user = await conn.QueryFirstOrDefaultAsync<User>(
                    "select id, email, password from accounts where email = @p_email",
                    new { p_email = data.Email }
                );

                if (user == null || user.Password == null)
                {
                    return Unauthorized("Invalid credentials");
                }

                var passwordResult = _passwordHasher.VerifyHashedPassword(user, user.Password, data.Password);

                if (passwordResult == PasswordVerificationResult.Failed)
                {
                    return Unauthorized("Invalid credentials");
                }

                var token = _token.GenerateToken(new User { Id = user.Id });
                return Ok(new
                {
                    Token = token,
                });
            }
        }
        catch (Exception e)
        {
            return StatusCode(500, $"An error occurred: {e.Message}");
        }
    }

    [HttpPost("/user/metadata")]
    [Authorize]
    public async Task<IActionResult> GetUserMetadata()
    {
        try
        {
            using var conn = _database.GetConnection();

            var metadata = await conn.QuerySingleOrDefaultAsync<UserMetadata>(
                "select allIncome, allExpense, monthIncome, monthExpense, weekIncome, weekExpense, startDate::varchar from accounts where id = @p_id",
                new { p_id = _token.GetUserId() }
            );

            if (metadata == null)
            {
                return NotFound();
            }

            return Ok(new UserMetadata
            {
                AllIncome = metadata.AllIncome,
                AllExpense = metadata.AllExpense,
                MonthIncome = metadata.MonthIncome,
                MonthExpense = metadata.MonthExpense,
                WeekIncome = metadata.WeekIncome,
                WeekExpense = metadata.WeekExpense,
                StartDate = DateOnly.ParseExact(metadata.StartDate, "yyyy-MM-dd").ToString("dd-MM-yyyy")
            });
        }
        catch (Exception e)
        {
            return StatusCode(500, $"An error occurred: {e.Message}");
        }
    }
}