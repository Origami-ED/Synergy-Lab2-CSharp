using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Lab2_Part3.Controllers
{
    [Route("user")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public UsersController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] UserRequest request)
        {
            string login = request.Login.Trim();
            if (await _context.Users.AnyAsync(u => u.Login == login))
                return Conflict(new { message = "Пользователь с таким логином уже существует" });

            var user = new User { Login = login, PassHash = request.PassHash.ToLowerInvariant() };
            _context.Users.Add(user);
            if (!await SaveChangesAsync())
                return Conflict(new { message = "Пользователь с таким логином уже существует" });

            return CreatedAtAction(nameof(GetUser), new { id = user.Id },
                new { message = "Пользователь успешно создан", id = user.Id });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound(new { message = "Пользователь не найден" });
            return Ok(new { user.Id, user.Login });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UserRequest request)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound(new { message = "Пользователь не найден" });

            string login = request.Login.Trim();
            if (await _context.Users.AnyAsync(u => u.Login == login && u.Id != id))
                return Conflict(new { message = "Пользователь с таким логином уже существует" });

            user.Login = login;
            user.PassHash = request.PassHash.ToLowerInvariant();
            if (!await SaveChangesAsync())
                return Conflict(new { message = "Пользователь с таким логином уже существует" });

            return Ok(new { message = "Данные пользователя обновлены" });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound(new { message = "Пользователь не найден" });

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Пользователь удален" });
        }

        private async Task<bool> SaveChangesAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqliteException
                { SqliteExtendedErrorCode: 2067 })
            {
                // Уникальный индекс защищает от дубликатов даже при параллельных запросах.
                return false;
            }
        }
    }
}
