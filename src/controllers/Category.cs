using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Utils;
using Dapper;
using Models;

namespace Controllers;

[Route("/category")]
[ApiController]
[Authorize]

public class CategoryController(Database database, Token token) : ControllerBase
{
    private readonly Database _database = database;
    private readonly Token _token = token;

    [HttpPost("list")]
    public async Task<IActionResult> GetCategories()
    {
        try
        {
            using var conn = _database.GetConnection();

            var parameters = new DynamicParameters();
            parameters.Add("p_accountId", _token.GetUserId());

            var categories = await conn.QueryAsync<Category>(@"
            select id, name, icon, type, createdAt, updatedAt 
            from categories where accountId = @p_id 
            order by createdAt
            ", new { p_id = _token.GetUserId() });

            return Ok(new { Categories = categories });

        }
        catch (Exception e)
        {
            return StatusCode(500, $"An error occurred: {e.Message}");
        }
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateCategory([FromBody] CategoryCreate data)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }
        try
        {
            using var conn = _database.GetConnection();
            var values = new
            {
                p_accountId = _token.GetUserId(),
                p_name = data.Name,
                p_icon = data.Icon,
                p_type = (short)data.Type,
            };

            var result = await conn.QuerySingleAsync<short>("select * from add_category(@p_accountId, @p_name, @p_icon, @p_type)", values);

            return result switch
            {
                -1 => Ok("Category created successfully"),
                2 => Conflict("Category already exists"),
                _ => StatusCode(500, "Failed to create category")
            };
        }
        catch (Exception e)
        {
            return StatusCode(500, $"An error occurred: {e.Message}");
        }
    }

    [HttpPost("update")]
    public async Task<IActionResult> UpdateCategory([FromBody] CategoryUpdate data)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }
        try
        {
            using var conn = _database.GetConnection();
            var values = new
            {
                p_id = data.Id,
                p_accountId = _token.GetUserId(),
                p_name = data.Name,
                p_icon = data.Icon,
                p_type = (short)data.Type,
            };

            var result = await conn.QuerySingleAsync<short>("select * from update_category(@p_id, @p_accountId, @p_name, @p_icon, @p_type)", values);

            return result switch
            {
                -1 => Ok("Category updated successfully"),
                1 => NotFound("Category not found"),
                2 => Conflict("Category already exists"),
                _ => StatusCode(500, "Failed to update category")
            };
        }
        catch (Exception e)
        {
            return StatusCode(500, $"An error occurred: {e.Message}");
        }
    }

    [HttpPost("delete")]
    public async Task<IActionResult> DeleteCategory([FromBody] CategoryDelete data)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }
        try
        {
            using var conn = _database.GetConnection();
            var values = new
            {
                p_id = data.Id,
                p_accountId = _token.GetUserId(),
            };

            var result = await conn.QuerySingleAsync<short>("select * from delete_category(@p_id, @p_accountId)", values);
            return result switch
            {
                -1 => Ok("Category deleted successfully"),
                1 => NotFound("Category not found"),
                _ => StatusCode(500, "Failed to delete category")
            };
        }
        catch (Exception e)
        {
            return StatusCode(500, $"An error occurred: {e.Message}");
        }
    }
}