using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpreadCheetah;
using Utils;
using Dapper;
using Models;

namespace Controllers;

[Route("/transaction")]
[ApiController]
[Authorize]
public class TransactionController(Database database, Token token) : ControllerBase
{
    private readonly Database _database = database;
    private readonly Token _token = token;

    private static DateTime GetIstTime(DateTime x)
    {
        var istTime = x.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(x, DateTimeKind.Local)
            : x;

        return istTime.Kind == DateTimeKind.Utc
            ? TimeZoneInfo.ConvertTimeFromUtc(istTime, TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata"))
            : istTime;
    }

    [HttpPost("list")]
    public async Task<IActionResult> GetTransactions([FromBody] GetTransaction data)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            using var conn = _database.GetConnection();

            var limit = int.Min(30, data.Limit);
            var page = data.Page;
            var offset = (page - 1) * limit;

            var whereClause = "where t1.accountId = @p_accountId";

            var parameters = new DynamicParameters();
            parameters.Add("p_accountId", _token.GetUserId());
            parameters.Add("p_limit", limit);
            parameters.Add("p_offset", offset);

            if (data.Type.HasValue)
            {
                whereClause += " and t2.type = @p_type";
                parameters.Add("p_type", (short)data.Type.Value);
            }

            if (data.CategoryId.HasValue)
            {
                whereClause += " and t2.id = @p_id";
                parameters.Add("p_id", data.CategoryId.Value);
            }

            if (data.StartDate.HasValue && data.EndDate.HasValue)
            {
                whereClause += " and t1.createdAt >= @p_start and t1.createdAt <= @p_end";
                parameters.Add("p_start", GetIstTime(data.StartDate.Value));
                parameters.Add("p_end", GetIstTime(data.EndDate.Value));

                var today = GetIstTime(DateTime.Now);
                if (data.StartDate.Value.Equals(today) && data.EndDate.Value.Equals(today))
                {
                    parameters.Add("p_limit", int.MaxValue);
                    parameters.Add("p_offset", 0);
                }
            }

            var queries = $@"
            select t1.id, t1.description, t1.amount, t1.createdAt, t1.updatedAt, t2.id as categoryId, t2.name as categoryName, t2.icon as categoryIcon, t2.type as Type
            from transactions t1 left join categories t2 on t1.categoryId = t2.id
            {whereClause}
            order by t1.createdAt desc
            limit @p_limit offset @p_offset;

            select count(*) from transactions t1 left join categories t2 on t1.categoryId = t2.id
            {whereClause};";

            using var multi = await conn.QueryMultipleAsync(queries, parameters);

            var Transactions = await multi.ReadAsync<Transaction>();
            var totalCount = await multi.ReadSingleAsync<int>();

            return Ok(new
            {
                Transactions,
                Total = totalCount,
                TotalPages = (int)Math.Ceiling((double)totalCount / limit),
                HasNext = page * limit < totalCount,
                HasPrevious = page > 1

            });

        }
        catch (Exception e)
        {
            return StatusCode(500, $"An error occurred: {e.Message}");
        }
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateTransaction([FromBody] TransactionCreate data)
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
                p_categoryId = data.CategoryId,
                p_description = data.Description,
                p_amount = data.Amount,
                p_createdAt = GetIstTime(data.CreatedAt)
            };
            var result = await conn.QuerySingleAsync<short>("select * from add_transaction(@p_accountId, @p_categoryId, @p_description, @p_amount, @p_createdAt)", values);

            return result switch
            {
                -1 => Ok("Transaction created successfully"),
                1 => NotFound("Category not found"),
                _ => StatusCode(500, "Failed to create transaction")
            };
        }
        catch (Exception e)
        {
            return StatusCode(500, $"An error occurred: {e.Message}");
        }
    }

    [HttpPost("update")]
    public async Task<IActionResult> UpdateTransaction([FromBody] TransactionUpdate data)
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
                p_categoryId = data.CategoryId,
                p_description = data.Description,
                p_amount = data.Amount,
                p_createdAt = GetIstTime(data.CreatedAt)
            };
            var result = await conn.QuerySingleAsync<short>("select * from update_transaction(@p_id, @p_accountId, @p_categoryId, @p_description, @p_amount, @p_createdAt)", values);

            return result switch
            {
                -1 => Ok("Transaction updated successfully"),
                1 => NotFound("Category not found"),
                3 => NotFound("Transaction not found"),
                _ => StatusCode(500, "Failed to update transaction")
            };
        }
        catch (Exception e)
        {
            return StatusCode(500, $"An error occurred: {e.Message}");
        }
    }

    [HttpPost("delete")]
    public async Task<IActionResult> DeleteTransaction([FromBody] TransactionDelete data)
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

            var result = await conn.QuerySingleAsync<short>("select * from delete_transaction(@p_id, @p_accountId)", values);
            return result switch
            {
                -1 => Ok("Transaction deleted successfully"),
                3 => NotFound("Transaction not found"),
                _ => StatusCode(500, "Failed to delete transaction")
            };
        }
        catch (Exception e)
        {
            return StatusCode(500, $"An error occurred: {e.Message}");
        }
    }

    [HttpPost("export")]
    public async Task<IActionResult> ExportTransactions([FromBody] ExportTransactions data)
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
                p_startDate = GetIstTime(data.StartDate),
                p_endDate = GetIstTime(data.EndDate)
            };
            var transactions = (await conn.QueryAsync<Transaction>(@"
            select t1.id, t1.categoryId, t1.description, t1.amount, t1.createdAt, t1.updatedAt, 
                t2.name as categoryName, t2.icon as categoryIcon, t2.type
            from transactions t1 left join categories t2 
            on t1.categoryId = t2.id
            where t1.accountId = @p_accountId and t1.createdAt >= @p_startDate and t1.createdAt <= @p_endDate
            order by t1.createdAt desc
            ", values)).ToList();

            using var stream = new MemoryStream();
            await using var spreadsheet = await Spreadsheet.CreateNewAsync(stream);
            await spreadsheet.StartWorksheetAsync("Sheet 1");

            Cell[] headers = [
                new("ID"),
                new("Description"),
                new("Amount"),
                new("Category"),
                new("Type"),
                new("Created At"),
                new("Updated At")
            ];

            await spreadsheet.AddRowAsync(headers);

            foreach (var t in transactions)
            {
                Cell[] row = [
                    new(t.Id),
                    new(t.Description),
                    new(t.Amount),
                    new($"{t.CategoryName} {t.CategoryIcon}"),
                    new(t.Type.ToString()),
                    new(t.CreatedAt.ToString("dd-MM-yyyy HH:mm:ss")),
                    new(t.UpdatedAt.ToString("dd-MM-yyyy HH:mm:ss"))
                ];
                await spreadsheet.AddRowAsync(row);
            }
            await spreadsheet.FinishAsync();

            stream.Position = 0;
            var fileName = "transactions.xlsx";
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception e)
        {
            return StatusCode(500, $"An error occurred: {e.Message}");
        }

    }
}